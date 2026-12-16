using SecretsLab.Api;
using SecretsLab.Api.Secrets;

try
{
    var app = SecretsLabApp.Build(args);
    app.Run();
    return 0;
}
catch (SecretConfigurationException ex)
{
    // Mesaj yalnızca eksik anahtar adlarını içerir; secret değeri asla yazdırılmaz.
    Console.Error.WriteLine($"[secrets-lab] Başlatma durduruldu: {ex.Message}");
    return 1;
}
