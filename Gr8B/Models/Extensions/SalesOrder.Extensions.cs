using Gr8B.Infrastructure.Attributes;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class SalesOrder : Gr8B.Companies.ICompanyOwned
{
    /// <summary>Spółka zamówienia; klient i projekt muszą należeć do tej samej spółki (złożone FK, TSK-025).</summary>
    public string DataAreaId { get; set; } = null!;

    /// <summary>Token współbieżności (xmin PostgreSQL): edycja nieaktualnej wersji kończy się konfliktem.</summary>
    public uint Version { get; set; }

    /// <summary>Oferta źródłowa konwersji (TSK-023). Jedna oferta tworzy najwyżej jedno zamówienie (unikalny indeks, D13).</summary>
    public long? SourceQuotationRecId { get; set; }

    /// <summary>Wydana wersja oferty, z której migawki powstało zamówienie.</summary>
    public long? SourceQuotationVersionRecId { get; set; }


    [EntityAppField]
    [NotMapped]
    public string? AppNote { get; set; }

}
