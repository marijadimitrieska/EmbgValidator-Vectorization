using Microsoft.Extensions.VectorData;

namespace EmbgValidatorVectorization.Models
{
    public class EmbgChunkVector
    {
        [VectorStoreRecordKey]
        public Guid Id { get; set; }

        [VectorStoreRecordData]
        public string Source { get; set; } = string.Empty;

        [VectorStoreRecordData]
        public string Content { get; set; } = string.Empty;
        [VectorStoreRecordData]
        public long LastModifiedTicks { get; set; }

        [VectorStoreRecordVector(768, DistanceFunction = DistanceFunction.CosineSimilarity)]
        public ReadOnlyMemory<float> Vector { get; set; }

    }
}
