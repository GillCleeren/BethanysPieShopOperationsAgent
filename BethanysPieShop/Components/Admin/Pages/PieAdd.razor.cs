using BethanysPieShop.Contracts.Services;
using BethanysPieShop.Model;
using Microsoft.AspNetCore.Components;

namespace BethanysPieShop.Components.Admin.Pages
{
    public partial class PieAdd
    {
        [SupplyParameterFromForm]
        public Pie Pie { get; set; }

        [Inject]
        public IPieDataService PieDataService { get; set; } = default!;

        private string Message = string.Empty;
        private bool IsSaved = false;

        protected override void OnInitialized()
        {
            Pie ??= new();
        }

        private async Task OnSubmit()
        {
            await PieDataService.AddPie(Pie);
            IsSaved = true;
            Message = "Pie added successfully";
        }
    }
}
