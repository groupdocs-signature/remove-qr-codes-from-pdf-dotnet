# Removing QR Codes from PDF Documents in .NET

[![Product Page](https://img.shields.io/badge/Product%20Page-2865E0?style=for-the-badge&logo=appveyor&logoColor=white)](https://products.groupdocs.com/signature/net/)
[![Docs](https://img.shields.io/badge/Docs-2865E0?style=for-the-badge&logo=Hugo&logoColor=white)](https://docs.groupdocs.com/signature/net/)
[![Blog](https://img.shields.io/badge/Blog-2865E0?style=for-the-badge&logo=WordPress&logoColor=white)](https://blog.groupdocs.com/categories/groupdocs.signature-product-family/)
[![Free Support](https://img.shields.io/badge/Free%20Support-2865E0?style=for-the-badge&logo=Discourse&logoColor=white)](https://forum.groupdocs.com/c/signature/13)
[![Temporary License](https://img.shields.io/badge/Temporary%20License-2865E0?style=for-the-badge&logo=rocket&logoColor=white)](https://purchase.groupdocs.com/temp-license/100124)

## Quick Start

```bash
dotnet run
```

Three documents are written to `Result/`, then read back: the invoice with its payment code
gone, the ticket with its access codes gone and its calendar code kept, and the certificate with
no verification codes on either page.

## What This Repository Does

QR code removal is a GroupDocs.Signature capability for .NET that deletes codes it can find in a
document, either one at a time after a search or all of them by signature type. This repository
covers the three shapes that come up in practice: take one specific code off a document, take
several off while keeping one, and clear every code at once.

The documents it works on are the output of the companion sample that adds the codes, so the
pair forms a round trip - a paid invoice loses its payment code, a re-issued ticket loses its
access codes, a revoked certificate loses its verification link.

Run with GroupDocs.Signature 26.12.1 on .NET 10. All names, numbers and addresses are fictional.

## The One Thing to Know First

`Delete` writes into the document that is currently open. There is no output-path argument. If
you open the original and delete from it, the original is the file that changed.

Every method in this sample that deletes therefore copies the file first and opens the copy (the
List method only reads):

```csharp
File.Copy(sourcePath, outputPath, overwrite: true);
using var signature = new Signature(outputPath);
```

That one line is the difference between an archive copy and a lost original.

Removal is not redaction. In a PDF, `Delete` appends the change as an incremental update, so the
earlier revision - removed code included - is still inside the file and can be recovered from it.
Use removal to change what the page shows and what a search returns, not to erase data.

## Key Features

### What the library does here

- **Find then delete** - `Search` returns signature objects; hand one, or a list, to `Delete`
- **Delete by type** - `Delete(SignatureType.QrCode)` clears every QR code added by
  GroupDocs.Signature, with no search first
- **Keep what matters** - filter the search result by payload before deleting
- **Report per code** - `DeleteResult` carries `Succeeded` and `Failed` collections
- **Verify** - a search over the changed file proves what is left

### The limit worth knowing

Only codes that were added through the library's own `Sign` method are removed. A QR code that
was printed into the page by whatever produced the PDF is part of the page content, not a
signature, and removal leaves it alone. The same applies to `Delete(SignatureType.QrCode)`.

## Prerequisites

- .NET 10 SDK; the project is a console application
- GroupDocs.Signature 26.12.1 from NuGet
- Three input PDFs that already carry QR codes, included under `documents/`
- Optional licence: evaluation mode accepts documents of up to 2 pages, which covers these inputs

## Repository Structure

```
remove-qr-codes-from-pdf-dotnet/
|
├── Program.cs                                  four methods and Main
├── RemoveQrCodesFromPdf.csproj                 net10.0, GroupDocs.Signature 26.12.1
├── LICENSE                                     MIT
├── .gitignore                                  bin/, obj/, *.lic, Result/
├── .gitattributes                              line endings; PDFs as binary
└── documents/
    ├── invoice-with-payment-qr.pdf             one EPC payment code
    ├── event-ticket-with-qr-codes.pdf          entrance QR, calendar QR, Aztec stub
    └── certificate-with-verification-qr.pdf    two pages, one code each
```

### File Overview

- `Program.cs` - `RemovePaymentQrFromPaidInvoice`, `RemoveTicketAccessCodes`, `RemoveAllQrCodes`
  and `ListQrCodes`, plus a `Main` that runs all four and checks the counts.
- `documents/` - the inputs. Outputs go to `Result/`, which is gitignored because each run
  rewrites it.

## Implementation Examples

### Example 1: remove one code identified by its payload

```csharp
File.Copy(sourcePath, outputPath, overwrite: true);
using var signature = new Signature(outputPath);

List<QrCodeSignature> found =
    signature.Search<QrCodeSignature>(new QrCodeSearchOptions { AllPages = true });
QrCodeSignature? payment = found.FirstOrDefault(qr => qr.Text != null && qr.Text.StartsWith("BCD"));
if (payment == null)
{
    Console.WriteLine("Invoice: no payment QR code found");
    return false;
}

bool removed = signature.Delete(payment);
```

The payment code is recognised by its payload rather than by position: an EPC payment block
always starts with the service tag `BCD`, so that prefix identifies it whatever page or corner it
sits in. `Delete` with a single signature returns a bool.

### Example 2: remove several codes and keep one

```csharp
var accessCodes = new List<BaseSignature>();
foreach (QrCodeSignature qr in
         signature.Search<QrCodeSignature>(new QrCodeSearchOptions { AllPages = true }))
{
    bool isCalendarCode = qr.Text != null && qr.Text.StartsWith("BEGIN:VEVENT");
    if (!isCalendarCode)
    {
        accessCodes.Add(qr);
    }
}

DeleteResult result = signature.Delete(accessCodes);
Console.WriteLine($"Ticket: {result.Succeeded.Count} access code(s) removed, {result.Failed.Count} failed -> {outputPath}");
```

A re-issued ticket must lose its entrance code and its Aztec stub while the "add to calendar"
code stays usable. The calendar payload starts with `BEGIN:VEVENT`, so the filter is an
exclusion rather than a list of things to delete - new access codes added later are covered
automatically.

One `Delete` call takes the whole list, and `DeleteResult` reports both outcomes. The search
finds QR and Aztec codes together, so no second pass is needed for the stub.

### Example 3: clear every QR code at once

```csharp
File.Copy(sourcePath, outputPath, overwrite: true);
using var signature = new Signature(outputPath);

DeleteResult result = signature.Delete(SignatureType.QrCode);
foreach (BaseSignature removed in result.Succeeded)
{
    Console.WriteLine($"  removed QR code on page {removed.PageNumber}");
}
```

No search first. For a revoked certificate that should no longer carry its verification code,
this removes the code from every page in one call. `Succeeded` still lists each removed code with
its page, which is what you log.

### Example 4: prove the document is clean

```csharp
using var signature = new Signature(path);
List<QrCodeSignature> found =
    signature.Search<QrCodeSignature>(new QrCodeSearchOptions { AllPages = true });
Console.WriteLine($"{Path.GetFileName(path)}: {found.Count} QR code(s) left");
foreach (QrCodeSignature qr in found)
{
    string firstLine = (qr.Text ?? string.Empty).Split('\n')[0].Trim();
    Console.WriteLine($"  page {qr.PageNumber}, {qr.EncodeType.TypeName}: {firstLine}");
}
```

Removal is the kind of operation where "it returned true" is not the same as "the document is
clean". The run checks the counts: the invoice ends with zero codes, the ticket with exactly one
- its calendar code - and the certificate with zero.

Printing only the first line of the payload keeps the output readable, because an EPC block and
a calendar entry are both multi-line.

## Why not just re-generate the document without the code?

Because the signed artefact is often the record. An invoice that has been sent, a certificate
that was issued, a ticket already in somebody's wallet - re-rendering them from source gives a
different file, with a new timestamp and possibly a different layout, and loses whatever else
was added after generation.

Removing one signature appends a small update to the file and leaves the rest of the content as it
was.

## Best Practices

Copy before you open. `Delete` has no output path, so the file you open is the file you change.

Identify codes by payload, not by coordinates. `Text.StartsWith("BCD")` survives a layout change;
`Left = 420` does not.

Prefer an exclusion filter when you mean "everything except". Listing what to keep is stable as
documents gain codes; listing what to remove goes stale.

Check `Failed` as well as `Succeeded`. A `DeleteResult` with failures is a partial removal, and
for a document that is about to be archived that difference matters.

Always verify. I would treat the final search as part of the removal rather than a test, because
it is the only step that reports the document's real state rather than the call's return value.

## Related Resources

* **Adding the Same Codes** - the companion sample that puts the payment, access, calendar and
  verification codes on these documents:
  [Read the article](https://docs.groupdocs.com/signature/net/use-cases/qr-codes-on-pdf-invoices-tickets-payments/)

* **4 Methods to Remove QR Codes from PDF Documents in .NET** - the method-by-method guide with the
  considerations for each:
  [Read the article](https://docs.groupdocs.com/signature/net/use-cases/remove-qr-codes-from-pdf/)

* **How to Remove QR Codes from PDFs in .NET: Comparing Three Delete Methods** - the same build
  explained end to end:
  [Read the article](https://blog.groupdocs.com/signature/remove-qr-codes-from-pdf-net/)

* **Delete QR Code Signatures from Documents** - the reference page for the delete API:
  [Read the article](https://docs.groupdocs.com/signature/net/delete-qr-code-signatures-from-documents/)

* **Advanced Search for QR Code Signatures** - the search options the filters above rely on:
  [Read the article](https://docs.groupdocs.com/signature/net/advanced-search-for-qr-code-signatures/)

## Keywords

`remove qr code pdf`, `delete qr code c#`, `groupdocs signature`, `deleteresult`,
`signaturetype.qrcode`, `epc payment code`, `paid invoice archive`, `revoked certificate`,
`reissued ticket`, `qr code search`, `delete signature by payload`, `aztec code`,
`keep calendar code`, `dotnet pdf`, `signature removal`, `document archive`, `allpages`,
`basesignature`, `qrcodesignature`, `pdf cleanup`

## Support

For technical support, visit:
- [Free Support Forum](https://forum.groupdocs.com/c/signature/13)
- [Product Documentation](https://docs.groupdocs.com/signature/net/)
- [API Reference](https://reference.groupdocs.com/signature/net/)
- [Get Temporary License](https://purchase.groupdocs.com/temp-license/100124)
