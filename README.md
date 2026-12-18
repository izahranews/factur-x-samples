# Factur-X sample invoices for the French e-invoicing reform

Eight Factur-X / ZUGFeRD files to test your reader, importer, accounting tool or approved-platform integration. Each one
comes as a PDF/A-3 with the XML embedded, as the XML alone, and with its validation reports.

**Every file passes the official French reform rules** (FNFE schematrons V1.4.0.04) **and** the Mustang validator.
Both matter: Mustang does not apply the French rules (BR-FR) to an EN 16931 file, so a "valid" Mustang report alone
proves nothing about the French reform.

All companies, people and references are fictional.

| File | What it shows | Billing framework (BT-23) |
|---|---|---|
| `01-basic-wl` | BASIC WL profile: VAT breakdown, no lines | M1 |
| `02-basic` | BASIC profile: with lines | M1 |
| `03-en16931` | EN 16931 profile: two VAT rates and a line discount | M1 |
| `04-credit-note` | Partial credit note that refers to invoice 03 | M1 |
| `05-exempt` | A standard line and a VAT-exempt line with its VATEX code | S1 |
| `06-already-paid` | Services already paid: nothing left to pay, due date = payment date | S2 |
| `07-reverse-charge` | Services from France to Germany, category AE | S1 |
| `08-intra-community-supply` | Goods from France to Germany, category K | B1 |

Files 01 to 03 are the same invoice in the three profiles the French reform accepts, so you can compare what each one
carries. MINIMUM is not included: it cannot carry the mandatory mentions or the electronic addresses, and it is not
accepted as an invoice in France.

- PDF and XML files: [`samples/`](samples)
- Reports: [`validation/`](validation)

## What the French rules require, and where it is in the XML

| Rule (FNFE V1.4) | What | Where |
|---|---|---|
| BR-FR-08 | Billing framework BT-23: `B1` goods, `S1` services, `M1` both; `B2/S2/M2` already paid; `B4/S4/M4` final invoice after a deposit; `B7/S7` already e-reported | `ExchangedDocumentContext/BusinessProcessSpecifiedDocumentContextParameter/ID`, before BT-24 |
| BR-FR-05 | Three coded notes: `PMT` recovery charge, `PMD` late payment penalties, `AAB` early payment discount or its absence | `IncludedNote/SubjectCode` |
| BR-FR-12, BR-FR-13 | Electronic address of the buyer (BT-49) and of the seller (BT-34) | `URIUniversalCommunication/URIID` |

The note texts are examples: use your own terms. Files 07 and 08 go to a German buyer: they carry the French elements
too, so that they pass the French rules if sent through a French approved platform.

## The reports

- `validation/fnfe-V1.4.0.04.txt`: official FNFE schematrons V1.4.0.04 (French rules + Factur-X 1.09.2 rules), 15 checks,
  **0 failed, 0 warning**.
- `validation/<file>.mustang-2.27.0.xml`: Mustang 2.27.0 (`--action validate`): PDF/A-3, XSD, Factur-X schematron, all
  **valid, 0 error, 0 warning**. The remaining notices come from the German XRechnung rules (BR-DE): they do not
  concern Factur-X files.

## Check a file yourself

With Java and the Mustang command line tool:

```bash
java -jar Mustang-CLI-2.27.0.jar --action validate --source samples/03-en16931.pdf
```

For the French rules, download the FNFE schematrons from <https://fnfe-mpe.org/ressources/> and run the XSLT files
(XSLT 2.0, for example with Saxon-HE) on the XML files. To see a failure, remove the `BusinessProcessSpecifiedDocumentContextParameter`
element from `samples/03-en16931.xml`: rule BR-FR-08 fails.

## How they were made

[`generator/Program.cs`](generator/Program.cs) is the complete program. It uses
[Tallyprint + Factur-X](https://izwebservices.gumroad.com/l/tallyprint-facturx?utm_source=github&utm_medium=readme&utm_campaign=factur-x-samples)
2.0.0, our commercial .NET 10 library, so you need a copy to run it. You do not need it to use the samples.

The core of it:

```csharp
var invoice = new FacturXInvoice
{
    Document = document,                       // lines, dates, currency
    Seller = seller,
    Buyer = buyer,
    Profile = FacturXProfile.EN16931,
    BillingFramework = FrenchBillingFramework.M1,
    FrenchMentions = new FrenchMentions("Pénalités de retard : trois fois le taux d'intérêt légal."),
    DeliveryDate = new DateOnly(2026, 11, 28),
    Payment = new PaymentMeans(PaymentMeansCode.SepaCreditTransfer, iban),
};
byte[] pdf = FacturXPdf.Create(invoice);
```

The library checks the rules before it writes. Without the billing framework, an invoice between two French companies is
refused:

```
[BR-FR-08] BillingFramework: French rules apply: give the billing framework (BT-23), for example
FrenchBillingFramework.B1 for goods, S1 for services, M1 for both.
```

## Licence

The files in `samples/` and `validation/` are released under
[CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/): use them for anything. `generator/` is MIT. Tallyprint itself is not
part of this repository and has its own commercial licence.

A valid file is not a certification, Tallyprint is not an approved platform (PA), and nothing here is tax or legal advice.
