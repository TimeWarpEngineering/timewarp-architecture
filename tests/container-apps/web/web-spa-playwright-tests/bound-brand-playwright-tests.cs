#region Purpose
// Proves the Playwright brand suites follow a BrandOptions section that is not the template's.
#endregion

#region Design
// The four suites read IOptions<BrandOptions> from the host they start. This class starts that
// host with PostConfigure<BrandOptions> (the same hook brand-documents uses for a sample section)
// and calls the same methods. The sample is a green seed and an orange secondary, a 40px logo,
// the product name Northwind Traders, and two image files that already exist under wwwroot, so
// the browser's currentSrc is the bound path and the home heading is Welcome to that name.
// A purple-ramp, template-logo, or template-name assertion fails this sample; a read of the
// bound brand does not.
// Components_Should_AuthorNoStyleElements scans source and does not boot a host, so it is not repeated.
#endregion

namespace BoundBrandPlaywright_;

internal class Suites_Given_A_Rebranded_Host_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Suites_Given_A_Rebranded_Host_>();

  public static Task FirstPaint_Should_MatchTheSettledShell() =>
    FirstPaintPlaywright_.FirstPaint_Given_PrerenderedShell.FirstPaint_Should_MatchTheSettledShell(Rebrand);

  public static Task Rail_Should_KeepTheCardClearOfTheMenu() =>
    FirstPaintPlaywright_.FirstPaint_Given_PrerenderedShell.Rail_Should_KeepTheCardClearOfTheMenu(Rebrand);

  public static Task Phone_360px_Header_Drawer_And_ProfileMenu_Should_Work() =>
    NarrowShellPlaywright_.NarrowShell_Given_PhoneAndDesktop.Phone_360px_Header_Drawer_And_ProfileMenu_Should_Work(Rebrand);

  public static Task Desktop_1280px_Should_Keep_Full_Sidebar_And_Header_Unchanged() =>
    NarrowShellPlaywright_.NarrowShell_Given_PhoneAndDesktop.Desktop_1280px_Should_Keep_Full_Sidebar_And_Header_Unchanged(Rebrand);

  public static Task Location_Trail_Should_Stay_The_Same_For_Every_Route_To_A_Page() =>
    BreadcrumbPlaywright_.Breadcrumb_Given_Wasm.Location_Trail_Should_Stay_The_Same_For_Every_Route_To_A_Page(Rebrand);

  public static Task Open_Should_MoveFocusIn_TrapTab_And_ReturnFocusOnEscape() =>
    DesignSystemDrawerPlaywright_.DesignSystemDrawer_Given_Wasm.Open_Should_MoveFocusIn_TrapTab_And_ReturnFocusOnEscape(Rebrand);

  private static void Rebrand(IServiceCollection serviceCollection)
  {
    serviceCollection.PostConfigure<BrandOptions>
    (
      brandOptions =>
      {
        brandOptions.ProductName = "Northwind Traders";
        brandOptions.LogoSrc = "icon-512.png";
        brandOptions.LogoWidth = 120;
        brandOptions.LogoHeight = 40;
        brandOptions.SeedColor = "#0b6e4f";
        brandOptions.Icon192Src = "favicon-32x32.png";
        brandOptions.BrandTokenOptions = new BrandTokenOptions
        {
          Primary = "#0b6e4f",
          PrimaryHover = "#11865f",
          PrimaryActive = "#06492f",
          PrimarySoft = "#a7e3c8",
          Secondary = "#c2571a",
          SecondaryHover = "#d86a2b",
          SecondaryActive = "#8a3a0d",
          SecondaryBright = "#ff9a52",
          Highlight = "#d4a017",
          HighlightSoft = "#f7e3a1",
          Info = "#1f6fb2",
          PrimaryDark = "#7fd8b0",
          SecondaryDark = "#ffb27d",
          HighlightDark = "#f2c94c"
        };
      }
    );
  }
}
