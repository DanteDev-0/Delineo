using AutoMapper;
using Delineo.Core.Dto;
using Delineo.Core.Model;

namespace Delineo.Service.Mapper
{
    public class ArtifactProfile : Profile
    {
        public ArtifactProfile()
        {
            CreateMap<CreateArtifactDto, ManualArtifactMeasures>();
            CreateMap<CeramicMetrics, CalculatedArtifactMeasures>();

            CreateMap<CreateArtifactDto, CeramicArtifact>()
                .ForMember(dest => dest.ManualMeasures, opt => opt.MapFrom(src => src));

            CreateMap<CeramicArtifact, ArtifactDto>()
                .ForMember(dest => dest.ManualArtifactMeasures, opt => opt.MapFrom(src => src.ManualMeasures))
                .ForMember(dest => dest.CalculatedArtifactMeasures, opt => opt.MapFrom(src => src.CalculatedMeasures));

            CreateMap<CeramicArtifact, ArtifactListItemDto>()
                .ForMember(dest => dest.OuterHeightMm, opt => opt.MapFrom(src => src.CalculatedMeasures.OuterHeightMm))
                .ForMember(dest => dest.RimDiameterMm, opt => opt.MapFrom(src => src.CalculatedMeasures.RimDiameterMm))
                .ForMember(dest => dest.MaxBellyDiameterMm, opt => opt.MapFrom(src => src.CalculatedMeasures.MaxBellyDiameterMm))
                .ForMember(dest => dest.BaseDiameterMm, opt => opt.MapFrom(src => src.CalculatedMeasures.BaseDiameterMm));

        }
    }
}
 