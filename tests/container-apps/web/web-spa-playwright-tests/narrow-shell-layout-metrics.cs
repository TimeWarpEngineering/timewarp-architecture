#region Purpose
// DOM geometry measurement helpers for NarrowShell_Given_PhoneAndDesktop Playwright tests.
#endregion

namespace NarrowShellPlaywright_;

internal static class NarrowShellLayoutMetrics
{
  private static readonly JsonSerializerOptions JsonSerializerOptions = new() { PropertyNameCaseInsensitive = true };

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
    HeaderLayout? headerLayout = raw.Deserialize<HeaderLayout>(JsonSerializerOptions);
    headerLayout.ShouldNotBeNull();
    return headerLayout;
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
    DrawerHeaderMetrics? drawerHeaderMetrics = raw.Deserialize<DrawerHeaderMetrics>(JsonSerializerOptions);
    drawerHeaderMetrics.ShouldNotBeNull();
    return drawerHeaderMetrics;
  }

  internal static async Task<FooterLayout> MeasureFooterAsync(IPage page)
  {
    JsonElement raw = await page.EvaluateAsync<JsonElement>(
      """
      () => {
        const footerArea = document.querySelector('.fluent-layout-item[area=footer]');
        const contentArea = document.querySelector('.fluent-layout-item[area=content]');
        const footer = document.querySelector('.twe-footer');
        const mode = document.querySelector('[data-qa=RenderMode]');
        const nav = document.querySelector('[data-qa=FooterNav]');
        const links = Array.from(document.querySelectorAll('[data-qa=FooterLink]'));
        const areaRect = footerArea ? footerArea.getBoundingClientRect() : null;
        const contentRect = contentArea ? contentArea.getBoundingClientRect() : null;
        const modeRect = mode ? mode.getBoundingClientRect() : null;
        const linkBoxes = links.map(a => {
          const r = a.getBoundingClientRect();
          return {
            text: (a.textContent || '').trim(),
            href: a.getAttribute('href') || '',
            left: Math.round(r.left),
            right: Math.round(r.right),
            top: Math.round(r.top),
            bottom: Math.round(r.bottom),
          };
        });
        return {
          documentScrollWidth: document.documentElement.scrollWidth,
          footerScrollWidth: footer ? footer.scrollWidth : -1,
          footerClientWidth: footer ? footer.clientWidth : -1,
          footerTop: areaRect ? Math.round(areaRect.top) : -1,
          footerBottom: areaRect ? Math.round(areaRect.bottom) : -1,
          contentBottom: contentRect ? Math.round(contentRect.bottom) : -1,
          modeLeft: modeRect ? Math.round(modeRect.left) : -1,
          modeWidth: modeRect ? Math.round(modeRect.width) : 0,
          modeHeight: modeRect ? Math.round(modeRect.height) : 0,
          hasNav: nav !== null,
          navFlexWrap: nav ? getComputedStyle(nav).flexWrap : '',
          links: linkBoxes,
        };
      }
      """);
    FooterLayout? footerLayout = raw.Deserialize<FooterLayout>(JsonSerializerOptions);
    footerLayout.ShouldNotBeNull();
    return footerLayout;
  }

  internal static Task<string[]> VisibleMenuItemLabelsAsync(ILocator menuListLocator) =>
    menuListLocator.EvaluateAsync<string[]>(
      "el => Array.from(el.querySelectorAll('fluent-menu-item')).filter(i => getComputedStyle(i).display !== 'none').map(i => i.textContent.trim())");

  internal static Task WaitInteractiveAsync(IPage page) =>
    page.WaitForFunctionAsync
    (
      "() => { const e = document.querySelector('[data-qa=RenderMode]'); return e && e.dataset.mode !== 'Static'; }",
      null,
      new PageWaitForFunctionOptions { Timeout = 120_000 }
    );

  internal static Task WaitMobileLayoutReadyAsync(IPage page) =>
    page.WaitForFunctionAsync
    (
      "() => { const layout = document.querySelector('.fluent-layout'); const menu = document.querySelector('[data-qa=NavMenuButton]'); return layout && layout.hasAttribute('mobile') && menu && getComputedStyle(menu).display !== 'none'; }",
      null,
      new PageWaitForFunctionOptions { Timeout = 30_000 }
    );

  internal static Task WaitProfileLoadedAsync(IPage page) =>
    page.WaitForFunctionAsync
    (
      "() => { const name = document.querySelector('.profile-persona__name'); const img = document.querySelector('[data-qa=ProfileMenuTrigger] fluent-avatar img'); return Boolean(name && name.textContent && name.textContent.trim().length > 0 && (!img || (img.complete && img.naturalWidth > 0))); }",
      null,
      new PageWaitForFunctionOptions { Timeout = 30_000 }
    );

  internal static Task WaitDrawerStateAsync(IPage page, bool open) =>
    page.WaitForFunctionAsync
    (
      open
        ? "() => { const d = document.querySelector('fluent-drawer[hamburger]'); return d && d.shadowRoot && d.shadowRoot.querySelector('dialog[open]') !== null; }"
        : "() => { const d = document.querySelector('fluent-drawer[hamburger]'); return !d || !d.shadowRoot || d.shadowRoot.querySelector('dialog[open]') === null; }",
      null,
      new PageWaitForFunctionOptions { Timeout = 15_000 }
    );

  internal static Task<bool> IsFocusInsideDrawerAsync(IPage page) =>
    page.EvaluateAsync<bool>(
      "() => { const d = document.querySelector('fluent-drawer[hamburger]'); const a = document.activeElement; return Boolean(d && a && (a === d || d.contains(a))); }");

  internal static Task<bool> IsFocusOnHamburgerAsync(IPage page) =>
    page.EvaluateAsync<bool>(
      "() => { const h = document.querySelector('[data-qa=NavMenuButton]'); const a = document.activeElement; return Boolean(h && a && (a === h || h.contains(a))); }");

  internal sealed record FooterLinkBox(
    string Text,
    string Href,
    int Left,
    int Right,
    int Top,
    int Bottom);

  internal sealed record FooterLayout(
    int DocumentScrollWidth,
    int FooterScrollWidth,
    int FooterClientWidth,
    int FooterTop,
    int FooterBottom,
    int ContentBottom,
    int ModeLeft,
    int ModeWidth,
    int ModeHeight,
    bool HasNav,
    string NavFlexWrap,
    FooterLinkBox[] Links);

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
