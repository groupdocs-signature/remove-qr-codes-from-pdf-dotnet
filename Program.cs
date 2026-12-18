// Topic: Remove QR codes from PDF documents - take the payment code off a paid invoice, remove the access codes of a
// re-issued ticket while keeping its calendar code, and clear a revoked certificate's verification code from every page.
// Uses GroupDocs.Signature for .NET. All names, numbers and addresses in this sample are fictional.

using GroupDocs.Signature;
using GroupDocs.Signature.Domain;
using GroupDocs.Signature.Options;

namespace Demo.RemoveQrCodesFromPdf;

internal static class Program
{
    private const string DocsFolder = "documents";
    private const string ResultFolder = "Result";

    private static int Main()
    {
        Directory.CreateDirectory(ResultFolder);
        ApplyLicense();

        string invoice = Path.Combine(DocsFolder, "invoice-with-payment-qr.pdf");
        string ticket = Path.Combine(DocsFolder, "event-ticket-with-qr-codes.pdf");
        string certificate = Path.Combine(DocsFolder, "certificate-with-verification-qr.pdf");

        foreach (string file in new[] { invoice, ticket, certificate })
        {
            if (!File.Exists(file))
            {
                Console.Error.WriteLine($"Missing input: {Path.GetFullPath(file)}");
                return 1;
            }
        }

        string paidInvoice = Path.Combine(ResultFolder, "invoice-paid-without-payment-qr.pdf");
        string reissuedTicket = Path.Combine(ResultFolder, "event-ticket-access-codes-removed.pdf");
        string revokedCertificate = Path.Combine(ResultFolder, "certificate-verification-qr-removed.pdf");

        bool paymentRemoved = RemovePaymentQrFromPaidInvoice(invoice, paidInvoice);
        int accessCodesRemoved = RemoveTicketAccessCodes(ticket, reissuedTicket);
        int verificationCodesRemoved = RemoveAllQrCodes(certificate, revokedCertificate);

        Console.WriteLine();
        int leftOnInvoice = ListQrCodes(paidInvoice);
        int leftOnTicket = ListQrCodes(reissuedTicket);
        int leftOnCertificate = ListQrCodes(revokedCertificate);

        bool ok = paymentRemoved && leftOnInvoice == 0
                  && accessCodesRemoved == 2 && leftOnTicket == 1
                  && verificationCodesRemoved == 2 && leftOnCertificate == 0;
        Console.WriteLine();
        Console.WriteLine(ok ? "All QR codes were removed as expected." : "Unexpected result - check the lines above.");
        return ok ? 0 : 2;
    }

    private static void ApplyLicense()
    {
        // Point this at your .lic file to remove evaluation limits.
        // Get a free temporary licence: https://purchase.groupdocs.com/temporary-license
        const string licensePath = "REPLACE_WITH_YOUR_LICENSE_PATH";
        if (File.Exists(licensePath))
        {
            new License().SetLicense(licensePath);
            Console.WriteLine("[license] applied");
        }
        else
        {
            Console.WriteLine("[license] no licence set - running in evaluation mode");
        }
    }

    /// <summary>
    /// Removes the SEPA payment QR code from an invoice that has been paid, so the archived copy cannot be paid twice.
    /// </summary>
    /// <remarks>
    /// <c>Delete</c> saves the change into the document that was opened, so the invoice is copied to the output path
    /// first and only the copy is changed. <c>Search</c> with <see cref="QrCodeSearchOptions"/> finds the QR codes; the
    /// payment code is the one whose text starts with "BCD", the service tag of the EPC payment format. Passing one
    /// found signature to <c>Delete</c> returns true when it was removed.
    /// </remarks>
    private static bool RemovePaymentQrFromPaidInvoice(string sourcePath, string outputPath)
    {
        File.Copy(sourcePath, outputPath, overwrite: true);
        using var signature = new Signature(outputPath);

        List<QrCodeSignature> found = signature.Search<QrCodeSignature>(new QrCodeSearchOptions { AllPages = true });
        QrCodeSignature? payment = found.FirstOrDefault(qr => qr.Text != null && qr.Text.StartsWith("BCD"));
        if (payment == null)
        {
            Console.WriteLine("Invoice: no payment QR code found");
            return false;
        }

        bool removed = signature.Delete(payment);
        Console.WriteLine($"Invoice: payment QR code on page {payment.PageNumber} removed: {removed} -> {outputPath}");
        return removed;
    }

    /// <summary>
    /// Removes the entrance QR code and the Aztec stub code from a ticket that was re-issued, and keeps its
    /// "add to calendar" code.
    /// </summary>
    /// <remarks>
    /// <see cref="QrCodeSearchOptions"/> finds both symbologies, QR and Aztec. The calendar code is recognised by its
    /// payload, which starts with "BEGIN:VEVENT"; every other code on the ticket is an access code and goes into the
    /// list. One <c>Delete</c> call takes the whole list and returns a <see cref="DeleteResult"/>: <c>Succeeded</c>
    /// holds the removed codes and <c>Failed</c> the ones that could not be removed.
    /// </remarks>
    private static int RemoveTicketAccessCodes(string sourcePath, string outputPath)
    {
        File.Copy(sourcePath, outputPath, overwrite: true);
        using var signature = new Signature(outputPath);

        var accessCodes = new List<BaseSignature>();
        foreach (QrCodeSignature qr in signature.Search<QrCodeSignature>(new QrCodeSearchOptions { AllPages = true }))
        {
            bool isCalendarCode = qr.Text != null && qr.Text.StartsWith("BEGIN:VEVENT");
            if (!isCalendarCode)
            {
                accessCodes.Add(qr);
            }
        }

        DeleteResult result = signature.Delete(accessCodes);
        Console.WriteLine($"Ticket: {result.Succeeded.Count} access code(s) removed, {result.Failed.Count} failed -> {outputPath}");
        return result.Succeeded.Count;
    }

    /// <summary>
    /// Removes every QR code that GroupDocs.Signature added to a document - here the verification code on both
    /// pages of a revoked certificate.
    /// </summary>
    /// <remarks>
    /// <c>Delete(SignatureType.QrCode)</c> needs no search first: it removes the QR-code signatures on all pages in
    /// one call. Only codes that were added with the <c>Sign</c> method are removed. The returned
    /// <see cref="DeleteResult"/> lists each removed code with its page.
    /// </remarks>
    private static int RemoveAllQrCodes(string sourcePath, string outputPath)
    {
        File.Copy(sourcePath, outputPath, overwrite: true);
        using var signature = new Signature(outputPath);

        DeleteResult result = signature.Delete(SignatureType.QrCode);
        foreach (BaseSignature removed in result.Succeeded)
        {
            Console.WriteLine($"  removed QR code on page {removed.PageNumber}");
        }
        Console.WriteLine($"Certificate: {result.Succeeded.Count} QR code(s) removed, {result.Failed.Count} failed -> {outputPath}");
        return result.Succeeded.Count;
    }

    /// <summary>
    /// Prints the QR codes that are still in a document and returns how many there are.
    /// </summary>
    /// <remarks>
    /// Run it on the changed file to confirm a removal: a search with <c>AllPages</c> lists each remaining code with
    /// its page, symbology and the first line of its text.
    /// </remarks>
    private static int ListQrCodes(string path)
    {
        using var signature = new Signature(path);
        List<QrCodeSignature> found = signature.Search<QrCodeSignature>(new QrCodeSearchOptions { AllPages = true });
        Console.WriteLine($"{Path.GetFileName(path)}: {found.Count} QR code(s) left");
        foreach (QrCodeSignature qr in found)
        {
            string firstLine = (qr.Text ?? string.Empty).Split('\n')[0].Trim();
            Console.WriteLine($"  page {qr.PageNumber}, {qr.EncodeType.TypeName}: {firstLine}");
        }
        return found.Count;
    }
}
