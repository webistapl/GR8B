using System;

namespace Gr8B.Models;

/// <summary>
/// Zakończona operacja utworzenia dokumentu (US-007): pozwala rozpoznać ponowienie tego samego formularza po utracie
/// odpowiedzi i zwrócić zapisany wynik zamiast tworzyć duplikat. Tożsamość operacji to spółka, rodzaj dokumentu, konto
/// i token nadany formularzowi przez serwer. Wiersz powstaje w tej samej transakcji co dokument, więc po zatwierdzeniu
/// zawsze wskazuje dokument; wycofanie zapisu nie zostawia operacji bez dokumentu.
/// </summary>
public class DocumentCreateOperation
{
    public long RecId { get; set; }

    /// <summary>Kod spółki (Company.DataAreaId), w której utworzono dokument.</summary>
    public string DataAreaId { get; set; } = null!;

    /// <summary>Stały kod rodzaju dokumentu, np. <see cref="Gr8B.Engine.DocumentCreateOperations.SalesQuotation"/>.</summary>
    public string DocumentType { get; set; } = null!;

    /// <summary>Konto (Identity) wykonujące operację.</summary>
    public string AccountId { get; set; } = null!;

    /// <summary>Token jednej operacji tworzenia, nadany formularzowi przez serwer.</summary>
    public Guid OperationToken { get; set; }

    /// <summary>Skrót SHA-256 znormalizowanej treści żądania; inna treść z tym samym tokenem to konflikt.</summary>
    public string RequestHash { get; set; } = null!;

    /// <summary>RecId utworzonego dokumentu; uzupełniany w tej samej transakcji przed zatwierdzeniem.</summary>
    public long? DocumentRecId { get; set; }

    public DateTime CreatedDateTime { get; set; }
}
