using Microsoft.AspNetCore.Components;

namespace TiendaCry.Mobile;

public partial class MainPage : ContentPage
{
	public MainPage()
	{
		InitializeComponent();
	}

    public Task<bool> AbrirMembresiaAsync()
    {
        return blazorWebView.TryDispatchAsync(services =>
        {
            var navigation = services.GetRequiredService<NavigationManager>();
            navigation.NavigateTo("/mi-membresia");
        });
    }
}
