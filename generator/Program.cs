// Writes every sample of this repository. Companies, people and references are fictional.
// Needs the commercial Tallyprint.FacturX package. The generated files are free to use (CC0).
using System.Globalization;
using Tallyprint;
using Tallyprint.FacturX;
using Tallyprint.Pdf;

var output = Path.GetFullPath(args.Length > 0 ? args[0] : "../samples");
Directory.CreateDirectory(output);
var french = new PdfOptions { Culture = new CultureInfo("fr-FR") };

var seller = new FacturXParty
{
    Name = "Example Design Studio SAS", LegalId = "123456782", LegalIdScheme = "0002", VatId = "FR11123456782",
    AddressLine1 = "12 rue de l'Exemple", PostCode = "75011", City = "Paris", CountryCode = "FR", Email = "billing@example.com",
};
var frenchBuyer = new FacturXParty
{
    Name = "Client Exemple SARL", LegalId = "987654324", LegalIdScheme = "0002", VatId = "FR14987654324",
    AddressLine1 = "4 place du Modèle", PostCode = "69002", City = "Lyon", CountryCode = "FR", Email = "ap@example.com",
};
var germanBuyer = new FacturXParty
{
    Name = "Sample Trading GmbH", VatId = "DE123456789",
    AddressLine1 = "Beispielstraße 4", PostCode = "20457", City = "Hamburg", CountryCode = "DE", Email = "ap@example.com",
};

FacturXInvoice Invoice(string number, FacturXParty buyer, FrenchBillingFramework framework, params LineItem[] lines) => new()
{
    Document = new BusinessDocument
    {
        Kind = DocumentKind.Invoice, Number = number,
        IssueDate = new DateOnly(2026, 12, 1), DueDate = new DateOnly(2026, 12, 31), Currency = "EUR",
        Seller = seller.ToParty(), Buyer = buyer.ToParty(), Lines = [.. lines],
    },
    Seller = seller, Buyer = buyer, DeliveryDate = new DateOnly(2026, 11, 28),
    Payment = new PaymentMeans(PaymentMeansCode.SepaCreditTransfer, "FR1420041010050500013M02606"),
    // French reform rules (FNFE schematrons V1.4): billing framework BT-23, the three mandatory mentions (coded notes PMT,
    // PMD, AAB, also printed) and both electronic addresses. Applied to every sample, the German buyers included, so
    // that each file also passes the French rules.
    BillingFramework = framework,
    FrenchMentions = new FrenchMentions("Pénalités de retard : trois fois le taux d'intérêt légal."),
    FrenchRules = FrenchRules.Apply,
};

void Save(string name, FacturXInvoice invoice)
{
    File.WriteAllBytes(Path.Combine(output, name + ".pdf"), FacturXPdf.Create(invoice, french));
    File.WriteAllText(Path.Combine(output, name + ".xml"), FacturXWriter.WriteXml(invoice));
}

LineItem design = new() { Description = "Logo design", Quantity = 1, UnitPrice = 1200m, TaxRate = 20 };
LineItem workshop = new() { Description = "Brand workshop", Quantity = 4, Unit = "h", UnitPrice = 95m, TaxRate = 20, DiscountPercent = 10 };
LineItem book = new() { Description = "Style guide (printed book)", Quantity = 3, UnitPrice = 24.50m, TaxRate = 5.5m };

// The same invoice in the three profiles the French reform accepts. Services and goods, neither ancillary: M1.
var standard = Invoice("INV-2026-00101", frenchBuyer, FrenchBillingFramework.M1, design, workshop, book);
Save("01-basic-wl", standard with { Profile = FacturXProfile.BasicWL });
Save("02-basic", standard with { Profile = FacturXProfile.Basic });
Save("03-en16931", standard);

// A credit note for one hour of the workshop.
var credit = CreditNoteBuilder.Credit(standard.Document, CreditLedger.Empty(standard.Document.Number),
    [new CreditRequest(1, 1)], "CRN-2026-00012", new DateOnly(2026, 12, 10));
Save("04-credit-note", standard with
{
    Document = credit.CreditNote, PrecedingInvoiceDate = standard.Document.IssueDate,
    PaymentTerms = "Refunded by bank transfer within 15 days",
});

// A 0 % rate must say why it is 0 %.
LineItem Zero(string text, decimal price) => new() { Description = text, Quantity = 1, UnitPrice = price, TaxRate = 0 };
Dictionary<decimal, TaxCategoryInfo> Because(VatCategory category, string? reason = null, string? code = null)
    => new() { [0m] = new(category, reason, code) };

Save("05-exempt", Invoice("INV-2026-00102", frenchBuyer, FrenchBillingFramework.S1, design, Zero("Vocational training", 300m)) with
{
    Categories = Because(VatCategory.Exempt, "Exonération de TVA, article 261-4-4° du CGI", "VATEX-FR-CGI261-4"),
});

// S2: services already paid. Nothing is left to pay and the due date is the day it was paid.
var paid = Invoice("INV-2026-00103", frenchBuyer, FrenchBillingFramework.S2, design);
paid = paid with { Document = paid.Document with { AmountPaid = DocumentCalculator.Calculate(paid.Document).GrossTotal, DueDate = new DateOnly(2026, 12, 1) } };
Save("06-already-paid", paid);

Save("07-reverse-charge", Invoice("INV-2026-00104", germanBuyer, FrenchBillingFramework.S1, Zero("Software consulting", 2400m)) with
{
    Categories = Because(VatCategory.ReverseCharge),
});
Save("08-intra-community-supply", Invoice("INV-2026-00105", germanBuyer, FrenchBillingFramework.B1, Zero("Printed style guides, 40 copies", 980m)) with
{
    Categories = Because(VatCategory.IntraCommunity), DeliverToCountryCode = "DE",
});

// What a refusal looks like: the 0 % line without its VAT category.
foreach (var error in FacturXValidator.Validate(Invoice("INV-2026-00106", frenchBuyer, FrenchBillingFramework.S1, Zero("Vocational training", 300m)) with { BillingFramework = null }))
    Console.WriteLine($"Refused: [{error.Rule}] {error.Field}: {error.Message}");

// And reading a received file back.
var read = FacturXReader.Read(File.ReadAllBytes(Path.Combine(output, "03-en16931.pdf")));
Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
    $"Read {read.Number}: {read.Lines.Count} lines, taxable {read.Totals.TaxBasisTotal} {read.Currency}, VAT {read.Totals.TaxTotal}"));
