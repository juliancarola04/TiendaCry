using Android.App;
using Android.Content.PM;
using Android.OS;
using TiendaCry.Mobile.Services;

namespace TiendaCry.Mobile;

[IntentFilter(
    new[] { global::Android.Content.Intent.ActionView },
    Categories = new[]
    {
        global::Android.Content.Intent.CategoryDefault,
        global::Android.Content.Intent.CategoryBrowsable
    },
    DataScheme = "tiendacry",
    DataHost = "pagos",
    DataPath = "/retorno")]

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        if (savedInstanceState == null)
        {
            RecibirRetorno(Intent);
        }
    }

    protected override void OnNewIntent(global::Android.Content.Intent? intent)
    {
        base.OnNewIntent(intent);
        RecibirRetorno(intent);
    }

    private static void RecibirRetorno(global::Android.Content.Intent? intent)
    {
        var enlace = intent?.Data;

        if (intent?.Action != global::Android.Content.Intent.ActionView ||
            enlace?.Scheme != "tiendacry" ||
            enlace.Host != "pagos" ||
            enlace.Path != "/retorno")
        {
            return;
        }

        IPlatformApplication.Current?.Services
            .GetRequiredService<RetornoPagoService>()
            .SolicitarRetorno();
    }
}
