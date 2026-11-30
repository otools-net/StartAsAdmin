namespace Otools.Net.StartAsAdmin.Infrastructure.Security;

/// <summary>Who signed a file, as far as a pin is concerned.</summary>
/// <param name="Subject">Subject of the signing certificate (e.g. <c>CN=Contoso Ltd, O=Contoso Ltd, …</c>).</param>
/// <param name="OriginalFileName">The signed version resource's original file name (e.g. <c>Monitor.exe</c>).</param>
internal sealed record SignerIdentity(string Subject, string OriginalFileName);
