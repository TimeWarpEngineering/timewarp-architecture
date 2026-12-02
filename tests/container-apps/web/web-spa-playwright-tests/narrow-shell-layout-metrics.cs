#region Purpose
// DOM geometry measurement helpers for NarrowShell_Given_PhoneAndDesktop Playwright tests.
#endregion

namespace NarrowShellPlaywright_;

using System.Text.Json;

internal static class NarrowShellLayoutMetrics
{
  private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

  internal static async Task<HeaderLayout> MeasurePhoneHeaderAsync(IPage page)
  {
    JsonElement raw = await page.EvaluateAsync<JsonElement>(
      """
      () => {
        const isVisible = el => {
          if (!el) return false;
          const style = getComputedStyle(el);
          if (style.display === 'none' || style.visibility === 'hidden') return false;
          const r = el.getBoundingClientRect();
          return r.width > 0 && r.height > 0;
        };
        const box = el => {
          if (!el) return { left: -1, right: -1, top: -1, bottom: -1, width: 0, height: 0 };
          const r = el.getBoundingClientRect();
          return {
            left: Math.round(r.left),
            right: Math.round(r.right),
            top: Math.round(r.top),
            bottom: Math.round(r.bottom),
            width: Math.round(r.width),
            height: Math.round(r.height),
          };
        };
        const appBar = document.querySelector('.twe-appbar');
        const menu = document.querySelector('[data-qa=NavMenuButton] fluent-button') || document.querySelector('[data-qa=NavMenuButton]');
        const logo = document.querySelector('[data-qa=BrandLogo]');
        const searchField = document.querySelector('.twe-appbar__search-field');
        const searchButton = document.querySelector('[data-qa=SearchButton]');
        const ask = document.querySelector('[data-qa=AskAiButton]');
        const desktopTheme = document.querySelector('[data-qa=ThemeToggle]');
        const profile = document.querySelector('[data-qa=ProfileMenuTrigger]');
        const appBarBox = box(appBar);
        const menuBox = box(menu);
        const logoBox = box(logo);
        const searchButtonBox = box(searchButton);
        const askBox = box(ask);
        const profileBox = box(profile);
        return {
          scrollWidth: document.documentElement.scrollWidth,
          appBarTop: appBarBox.top,
          appBarBottom: appBarBox.bottom,
          menuVisible: isVisible(menu),
          menuLeft: menuBox.left,
          menuRight: menuBox.right,
          menuTop: menuBox.top,
          menuWidth: menuBox.width,
          menuHeight: menuBox.height,
          logoVisible: isVisible(logo),
          logoCurrentSrc: logo ? (logo.currentSrc || logo.getAttribute('src') || '') : '',
          logoWidth: logoBox.width,
          logoRight: logoBox.right,
          searchFieldVisible: isVisible(searchField),
          searchButtonVisible: isVisible(searchButton),
          searchButtonWidth: searchButtonBox.width,
          searchButtonHeight: searchButtonBox.height,
          searchButtonRight: searchButtonBox.right,
          askVisible: isVisible(ask),
          askWidth: askBox.width,
          askHeight: askBox.height,
          askRight: askBox.right,
          desktopThemeVisible: isVisible(desktopTheme),
          profileVisible: isVisible(profile),
          profileWidth: profileBox.width,
          profileHeight: profileBox.height,
          profileRight: profileBox.right,
          profileBottom: profileBox.bottom,
          visibleHeaderText: appBar ? appBar.innerText : '',
        };
      }
      """);
    HeaderLayout? layout = raw.Deserialize<HeaderLayout>(JsonOptions);
    layout.ShouldNotBeNull();
    return layout;
  }

  internal static async Task<DrawerHeaderMetrics> MeasureDrawerHeaderAsync(IPage page)
  {
    JsonElement raw = await page.EvaluateAsync<JsonElement>(
      """
      () => {
        const d = document.querySelector('fluent-drawer[hamburger]');
        const dialog = d?.shadowRoot?.querySelector('dialog');
        const body = d?.querySelector('fluent-drawer-body');
        const title = body?.querySelector('span[slot=title]');
        const closeBtn = body?.querySelector('fluent-button[slot=close]');
        const homeIcon = d?.querySelector('.fluent-navitem svg');
        return {
          dialogScrollLeft: dialog ? Math.round(dialog.scrollLeft) : -1,
          dialogRight: dialog ? Math.round(dialog.getBoundingClientRect().right) : -1,
          titleLeft: title ? Math.round(title.getBoundingClientRect().left) : -1,
          homeIconLeft: homeIcon ? Math.round(homeIcon.getBoundingClientRect().left) : -1,
          closeRight: closeBtn ? Math.round(closeBtn.getBoundingClientRect().right) : -1,
        };
      }
      """);
    DrawerHeaderMetrics? metrics = raw.Deserialize<DrawerHeaderMetrics>(JsonOptions);
    metrics.ShouldNotBeNull();
    return metrics;
  }

  internal sealed record DrawerHeaderMetrics(
    int DialogScrollLeft,
    int DialogRight,
    int TitleLeft,
    int HomeIconLeft,
    int CloseRight);

  internal sealed record HeaderLayout(
    int ScrollWidth,
    int AppBarTop,
    int AppBarBottom,
    bool MenuVisible,
    int MenuLeft,
    int MenuRight,
    int MenuTop,
    int MenuWidth,
    int MenuHeight,
    bool LogoVisible,
    string LogoCurrentSrc,
    int LogoWidth,
    int LogoRight,
    bool SearchFieldVisible,
    bool SearchButtonVisible,
    int SearchButtonWidth,
    int SearchButtonHeight,
    int SearchButtonRight,
    bool AskVisible,
    int AskWidth,
    int AskHeight,
    int AskRight,
    bool DesktopThemeVisible,
    bool ProfileVisible,
    int ProfileWidth,
    int ProfileHeight,
    int ProfileRight,
    int ProfileBottom,
    string VisibleHeaderText);
}
