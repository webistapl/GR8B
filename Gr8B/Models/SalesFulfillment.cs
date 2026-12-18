namespace Gr8B.Models;

/// <summary>
/// Dziennik realizacji zamówienia (OP-03): potwierdzona dostawa towaru lub zaakceptowane wykonanie usługi. Wpis tylko do
/// dopisywania; błędny wpis koryguje się odwróceniem (TSK-032), nie edycją. Sam wpis nie tworzy dokumentu roboczego ani eksportu.
/// </summary>
public partial class SalesFulfillment
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = null!;
    public long SalesOrderRecId { get; set; }

    /// <summary>Numer wpisu w obrębie zamówienia, od 1.</summary>
    public int FulfillmentNo { get; set; }

    /// <summary>Klucz idempotencji formularza: ponowienie tej samej operacji zwraca ten wpis.</summary>
    public Guid RequestKey { get; set; }

    /// <summary>Jawna data biznesowa dostawy lub wykonania; osobno od czasu zapisu.</summary>
    public DateOnly ActualDate { get; set; }
    public string? Notes { get; set; }
    public DateTime ConfirmedDateTime { get; set; }
    public long ConfirmedByEmployeeId { get; set; }
    public string ConfirmedByAccount { get; set; } = null!;

    public virtual ICollection<SalesFulfillmentLine> Lines { get; set; } = new List<SalesFulfillmentLine>();
}

public static class FulfillmentKinds
{
    public const string Goods = "Goods";
    public const string Service = "Service";
}

public partial class SalesFulfillmentLine
{
    public long RecId { get; set; }
    public long FulfillmentRecId { get; set; }
    public long SalesOrderLineRecId { get; set; }

    /// <summary>Dodatnia ilość w jednostce zamówienia (bez dorozumianych przeliczeń).</summary>
    public decimal Qty { get; set; }

    /// <summary>Goods albo Service.</summary>
    public string Kind { get; set; } = null!;

    /// <summary>Towar: miejsce lub odbiorca dostawy (wymagane). Odnośnik do dowodu jest opcjonalny (obowiązek załącznika to parametr do uzgodnienia).</summary>
    public string? DeliveryPlace { get; set; }
    public string? ProofReference { get; set; }

    /// <summary>Usługa: opis wykonanego zakresu i osoba akceptująca (wymagane); protokół/karta opcjonalnie w <see cref="ProofReference"/>.</summary>
    public string? ServiceDescription { get; set; }
    public string? AcceptedByPerson { get; set; }

    public virtual SalesFulfillment Fulfillment { get; set; } = null!;
}
