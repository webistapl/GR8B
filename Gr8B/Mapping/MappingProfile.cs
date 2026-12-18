using AutoMapper;
using Gr8B.Models;
using Gr8B.ViewModels;

namespace Gr8B.Mapping
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<CustTableVM, CustTable>().ForMember(d => d.DataAreaId, o => o.Ignore());
                //.ForMember(dest => dest.CustomerType, opt => opt.Ignore()); // Ignorowanie nawigacji

            CreateMap<CustTable, CustTableVM>()
                .ForMember(dest => dest.CustomerType, opt => opt.MapFrom(src => src.CustomerType ?? new CustomerTypeTable()));

            CreateMap<SalesOrderVM, SalesOrder>()
                .ForMember(d => d.DataAreaId, o => o.Ignore());
            //.ForMember(dest => dest.CustomerType, opt => opt.Ignore()); // Ignorowanie nawigacji

            CreateMap<SalesOrder, SalesOrderVM>();
            //.ForMember(dest => dest.CustomerType, opt => opt.MapFrom(src => src.CustomerType ?? new CustomerTypeTable()));

            // Mapowanie ProjTable → ProjTableVM
            CreateMap<ProjTable, ProjTableVM>()
                .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src => src.CustId.HasValue
                    ? src.CustId.ToString()
                    : null)) // tymczasowo, jeśli nie masz nawigacji
                .ForMember(dest => dest.VendorName, opt => opt.MapFrom(src => src.VendId.HasValue
                    ? src.VendId.ToString()
                    : null))
                .ForMember(dest => dest.ManagerName, opt => opt.MapFrom(src => src.ManagerId != null
                    ? src.ManagerId.ToString()
                    : null))
                .ForMember(dest => dest.ProjTypeName, opt => opt.Ignore()) // jeśli chcesz mapować po ProjTypeNavigation, dostosuj
                .ForMember(dest => dest.PhaseName, opt => opt.Ignore())
                .ForMember(dest => dest.RiskLevelName, opt => opt.Ignore());

            // Mapowanie odwrotne
            // Autor i czas utworzenia/modyfikacji nigdy nie pochodzą z formularza; ustala je kontroler z kontraktu wykonawcy.
            CreateMap<ProjTableVM, ProjTable>()
            .ForMember(d => d.ProjId, o => o.Ignore()) // numer nadaje serwer (PRJ w spółce); formularz go nie zmienia
            .ForMember(d => d.DataAreaId, o => o.Ignore())
                .ForMember(d => d.PhaseCode, o => o.Ignore()) // faza zmienia się tylko operacją zmiany fazy (TSK-029)
                .ForMember(d => d.PhaseBeforeHold, o => o.Ignore())
                .ForMember(d => d.CreatedBy, o => o.Ignore())
                .ForMember(d => d.CreatedDate, o => o.Ignore())
                .ForMember(d => d.ModifiedBy, o => o.Ignore())
                .ForMember(d => d.ModifiedDate, o => o.Ignore());


            CreateMap<SalesOrderLineVM, SalesOrderLine>();

            CreateMap<SalesOrderLine, SalesOrderLineVM>();

            CreateMap<InventTable, InventTableVM>();

            CreateMap<InventTableVM, InventTable>();

            
        }
    }

}
