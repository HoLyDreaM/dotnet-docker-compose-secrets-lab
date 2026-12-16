using SecretsLab.Api.Secrets;

namespace SecretsLab.Tests;

public sealed class ConnectionStringInspectorTests
{
    [Fact]
    public void Sql_server_bicimindeki_dizede_parola_dondurulmez()
    {
        var summary = ConnectionStringInspector.Inspect(
            "Data Source=sql01;Initial Catalog=Orders;User Id=app;Password=gizli-deger;Encrypt=True");

        Assert.True(summary.Valid);
        Assert.Equal("sql01", summary.Server);
        Assert.Equal("Orders", summary.Database);
        Assert.True(summary.PasswordPresent);
        Assert.DoesNotContain("gizli-deger", summary.ToString());
    }

    [Fact]
    public void Parolasiz_dize_parola_yok_olarak_raporlanir()
    {
        var summary = ConnectionStringInspector.Inspect("Server=sql01;Database=Orders;Integrated Security=True");

        Assert.True(summary.Valid);
        Assert.False(summary.PasswordPresent);
        Assert.False(summary.UserPresent);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("bu bir bağlantı dizesi değil")]
    public void Gecersiz_veya_bos_dize_gecersiz_sayilir(string? value)
    {
        var summary = ConnectionStringInspector.Inspect(value);

        Assert.False(summary.Valid);
        Assert.Null(summary.Server);
    }
}
