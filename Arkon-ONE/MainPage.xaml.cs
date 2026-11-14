using Arkon_ONE.Components;
using Microsoft.AspNetCore.Components.WebView.Maui;

namespace Arkon_ONE
{
    public partial class MainPage : ContentPage
    {
        public MainPage()
        {
            InitializeComponent();
            blazorWebView.RootComponents.Add(new RootComponent
            {
                Selector = "#app",
                ComponentType = typeof(Routes)
            });
        }
    }
}
