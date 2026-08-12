using InsuranceCopilot.Domain.Entities;
using InsuranceCopilot.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Qdrant.Client;
using Qdrant.Client.Grpc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InsuranceCopilot.Infrastructure.Services
{
    public class QdrantVectorStoreService : IVectorStoreService
    {
        private readonly QdrantClient _qdrantClient;
        private readonly string _collectionName;
        private readonly ILogger<QdrantVectorStoreService> _logger;
        private const ulong VectorSize = 768;// Matching OpenAI 'text-embedding-3-small' dimension

        public QdrantVectorStoreService(IConfiguration config, ILogger<QdrantVectorStoreService> logger)
        {
            _logger = logger;

            var host = config["Qdrant:Host"] ?? "localhost";
            var port = int.TryParse(config["Qdrant:Port"], out var p) ? p : 6334; // gRPC default port
            var apiKey = config["Qdrant:ApiKey"];
            _collectionName = config["Qdrant:CollectionName"] ?? "insurance-policy-chunks";

            // Initialize Qdrant Client
            _qdrantClient = new QdrantClient(host, port, https: false, apiKey: apiKey);
        }

        /// <summary>
        /// Ensures the collection exists in Qdrant before executing operations.
        /// </summary>
        private async Task EnsureCollectionExistsAsync()
        {
            var exists = await _qdrantClient.CollectionExistsAsync(_collectionName);
            if (!exists)
            {
                _logger.LogInformation("Qdrant collection '{Collection}' not found. Creating...", _collectionName);

                await _qdrantClient.CreateCollectionAsync(
                    collectionName: _collectionName,
                    vectorsConfig: new VectorParams
                    {
                        Size = VectorSize,
                        Distance = Distance.Cosine
                    }
                );
            }
        }

        /// <summary>
        /// Inserts or updates DocumentChunks into Qdrant.
        /// </summary>
        public async Task IndexChunksAsync(IEnumerable<DocumentChunk> chunks)
        {
            await EnsureCollectionExistsAsync();

            var points = new List<PointStruct>();

            foreach (var chunk in chunks)
            {
                if (chunk.Vector == null || chunk.Vector.Length == 0)
                    continue;

                // Generate a valid UUID Point ID for Qdrant
                Guid pointId = Guid.TryParse(chunk.ChunkId, out var parsedGuid)
                    ? parsedGuid
                    : Guid.NewGuid();

                var point = new PointStruct
                {
                    Id = pointId,
                    Vectors = chunk.Vector,
                    Payload =
                {
                    ["policyId"] = chunk.PolicyId,
                    ["content"] = chunk.Content,
                    ["pageNumber"] = chunk.PageNumber
                }
                };

                points.Add(point);
            }

            if (points.Count > 0)
            {
                await _qdrantClient.UpsertAsync(_collectionName, points);
                _logger.LogInformation("Successfully indexed {Count} points into Qdrant collection '{Collection}'.", points.Count, _collectionName);
            }
        }

        /// <summary>
        /// Performs cosine similarity vector search in Qdrant, filtered optionally by PolicyId.
        /// </summary>
        public async Task<List<DocumentChunk>> SearchSimilarAsync(float[] queryVector, int topK, string? policyId = null)
        {
            await EnsureCollectionExistsAsync();

            Filter? filter = null;

            // Apply Qdrant metadata payload filter if policyId is provided
            if (!string.IsNullOrWhiteSpace(policyId))
            {
                filter = Conditions.MatchKeyword("policyId", policyId);
            }

            // Perform Nearest Neighbor Query
            var searchResults = await _qdrantClient.SearchAsync(
                collectionName: _collectionName,
                vector: queryVector,
                filter: filter,
                limit: (ulong)topK
            );

            var retrievedChunks = new List<DocumentChunk>();

            foreach (var hit in searchResults)
            {
                var payload = hit.Payload;

                string id = hit.Id.HasUuid ? hit.Id.Uuid : hit.Id.Num.ToString();
                string retrievedPolicyId = payload.TryGetValue("policyId", out var pId) ? pId.StringValue : string.Empty;
                string content = payload.TryGetValue("content", out var textVal) ? textVal.StringValue : string.Empty;
                int pageNumber = payload.TryGetValue("pageNumber", out var pageVal) ? (int)pageVal.IntegerValue : 1;

                retrievedChunks.Add(new DocumentChunk(
                    ChunkId: id,
                    PolicyId: retrievedPolicyId,
                    Content: content,
                    PageNumber: pageNumber
                ));
            }

            return retrievedChunks;
        }
    }
}
