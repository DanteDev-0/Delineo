namespace Delineo.Core.Model
{
    public sealed class ManualArtifactMeasures
    {
        public double RimThicknessMm { get; set; } //agiz dudak kenari et kalinligi
        public double? BellyThicknessMm { get; set; } // en siskin govde et kalinligi 
        public double? NeckThicknessMm { get; set; } // omuzdan boyna daralan et kalinligi
        public double? InnerHeightMm { get; set; } // ic derinlik
        public double MarkerSizeMm { get; set; } // kalibrasyon kagidi olculeri
    }
}
