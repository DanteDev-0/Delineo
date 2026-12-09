namespace Delineo.Core.Model
{
    public sealed class CalculatedArtifactMeasures
    {
        public double OuterHeightMm { get; set; } // dis yukselik
        public double RimDiameterMm { get; set; } // agiz acikligi capi 
        public double MaxBellyDiameterMm { get; set; } // en genis govde yeri
        public double BaseDiameterMm { get; set; } // kaide ile taban arasi mesafe
    }
}
