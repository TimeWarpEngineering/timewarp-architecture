#region Purpose
// Pins BrandOptions binding, the validator, /brand.css, /brand.json, /manifest.json, and the
// Fluent startup script.
#endregion

#region Design
// No host. The documents and the script are pure functions of BrandOptions. The validator is the
// same internal type ValidateOnStart runs. tokens.css is read from the repo so a default hex
// cannot drift from the fallback sheet: every declaration Render emits for new BrandOptions()
// resolves (through tokens.css var() references) to the same value in the same block.
// Web-server configuration is the one BrandOptions source, so there is no checked-in
// copy to compare. /brand.json is bound back through the configuration binder with every property
// set off its default, so a property BrandDocument does not write fails the round trip.
// The role-token guard for component CSS is BrandRoleTokens_Should_.
#endregion

namespace BrandOptions_;

[TestTag("Unit")]
internal class BrandOptions_Should_
{
  private const string TokensCssPath = "source/container-apps/web/projects/web-spa/wwwroot/css/tokens.css";

  private const string HuePattern = "^--twe-(purple|blue|green)";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<BrandOptions_Should_>();

  public static Task Accept_The_Checked_In_Brand_And_Reject_A_Bad_Seed_Logo_Or_Name()
  {
    BrandOptionsValidator brandOptionsValidator = new();
    brandOptionsValidator.Validate(new BrandOptions()).IsValid.ShouldBeTrue();

    brandOptionsValidator.Validate(new BrandOptions { SeedColor = "red" }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { LogoSrc = "javascript:alert(1)" }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { LogoSrc = "//cdn.example/mark.svg" }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { ProductName = " " }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { LogoHeight = 0 }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { BrandTokenOptions = new BrandTokenOptions { Primary = "purple" } }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { BrandTokenOptions = new BrandTokenOptions { PrimaryDark = "light" } }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { FaviconSrc = "javascript:alert(1)" }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { AppleTouchIconSrc = "" }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { Icon192Src = "//cdn.example/icon.png" }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { Icon512Src = "../icon.png" }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { OgImageSrc = "data:image/png;base64,AA" }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { ThemeColor = "teal" }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { BackgroundColor = "#12" }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { LogoAlt = "<b>" }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { FaviconSrc = "images/brand/favicon.svg" }).IsValid.ShouldBeTrue();

    brandOptionsValidator.Validate(new BrandOptions { LogoSrc = "https://cdn.example/mark.svg" }).IsValid.ShouldBeTrue();
    brandOptionsValidator.Validate(new BrandOptions { LogoSrc = "https://cdn.example/mark.svg?v=1" }).IsValid.ShouldBeTrue();
    brandOptionsValidator.Validate(new BrandOptions { LogoSrc = "https://cdn.example/mark.svg#mark" }).IsValid.ShouldBeTrue();
    brandOptionsValidator.Validate(new BrandOptions { LogoSrc = "https://cdn.example/mark.svg?v=1#mark" }).IsValid.ShouldBeTrue();
    brandOptionsValidator.Validate(new BrandOptions { LogoSrc = "/images/mark.svg" }).IsValid.ShouldBeTrue();
    brandOptionsValidator.Validate(new BrandOptions { LogoSrc = "/images/mark.svg?v=1" }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { LogoSrc = "images/mark.svg#mark" }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { SeedColor = " #abc " }).IsValid.ShouldBeTrue();

    brandOptionsValidator.Validate(new BrandOptions { LogoSrcDark = "" }).IsValid.ShouldBeTrue();
    brandOptionsValidator.Validate(new BrandOptions { LogoSrcDark = "images/brand/logo-dark.svg" }).IsValid.ShouldBeTrue();
    brandOptionsValidator.Validate(new BrandOptions { LogoSrcDark = "https://cdn.example/mark-dark.svg?v=1" }).IsValid.ShouldBeTrue();
    brandOptionsValidator.Validate(new BrandOptions { LogoSrcDark = "javascript:alert(1)" }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { LogoSrcDark = "//cdn.example/mark-dark.svg" }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { LogoSrcDark = "../logo-dark.svg" }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { LogoSrcDark = "images/logo dark.svg" }).IsValid.ShouldBeFalse();
    brandOptionsValidator.Validate(new BrandOptions { LogoSrcDark = "/images/logo-dark.svg?v=1" }).IsValid.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Bind_The_BrandOptions_Section_And_Keep_Unset_Token_Defaults()
  {
    ConfigurationBuilder configurationBuilder = new();
    configurationBuilder.AddInMemoryCollection(new Dictionary<string, string?>
    {
      ["BrandOptions:ProductName"] = "Northwind",
      ["BrandOptions:SeedColor"] = "#abc",
      ["BrandOptions:ExactRamp"] = "true",
      ["BrandOptions:Tokens:Primary"] = "#123456",
      ["BrandOptions:LogoSrcDark"] = "images/brand/logo-dark.svg"
    });

    BrandOptions boundBrandOptions = new();
    configurationBuilder.Build().GetSection(BrandOptions.SectionName).Bind(boundBrandOptions);

    boundBrandOptions.ProductName.ShouldBe("Northwind");
    boundBrandOptions.NormalizedSeedColor.ShouldBe("#abc");
    boundBrandOptions.ExactRamp.ShouldBeTrue();
    boundBrandOptions.BrandTokenOptions.Primary.ShouldBe("#123456");
    boundBrandOptions.BrandTokenOptions.Secondary.ShouldBe("#0085b2");
    boundBrandOptions.LogoSrc.ShouldBe(BrandOptions.DefaultLogoSrc);
    boundBrandOptions.LogoSrcDark.ShouldBe("images/brand/logo-dark.svg");
    boundBrandOptions.FaviconSrc.ShouldBe(BrandOptions.DefaultFaviconSrc);
    return Task.CompletedTask;
  }

  public static Task Fall_Back_LogoAlt_ThemeColor_And_BackgroundColor()
  {
    BrandOptions brandOptions = new() { ProductName = "Northwind", SeedColor = " #0a7d5a " };
    brandOptions.LogoSrcDark.ShouldBeEmpty();
    brandOptions.HasDarkLogo.ShouldBeFalse();
    brandOptions.EffectiveLogoSrcDark.ShouldBe(BrandOptions.DefaultLogoSrc);
    brandOptions.LogoSrc = "images/brand/logo.svg";
    brandOptions.EffectiveLogoSrcDark.ShouldBe("images/brand/logo.svg");
    brandOptions.LogoSrcDark = "images/brand/logo-dark.svg";
    brandOptions.HasDarkLogo.ShouldBeTrue();
    brandOptions.EffectiveLogoSrcDark.ShouldBe("images/brand/logo-dark.svg");
    brandOptions.EffectiveLogoAlt.ShouldBe("Northwind");
    brandOptions.EffectiveThemeColor.ShouldBe("#0a7d5a");
    brandOptions.EffectiveBackgroundColor.ShouldBe(BrandOptions.DefaultBackgroundColor);

    brandOptions.LogoAlt = "Northwind Traders";
    brandOptions.ThemeColor = "#112233";
    brandOptions.BackgroundColor = "#ffffff";
    brandOptions.EffectiveLogoAlt.ShouldBe("Northwind Traders");
    brandOptions.EffectiveThemeColor.ShouldBe("#112233");
    brandOptions.EffectiveBackgroundColor.ShouldBe("#ffffff");

    BrandOptions boundBrandOptions = new();
    new ConfigurationBuilder().Build().GetSection(BrandOptions.SectionName).Bind(boundBrandOptions);
    boundBrandOptions.ProductName = "Contoso";
    boundBrandOptions.SeedColor = "#123456";
    boundBrandOptions.EffectiveLogoAlt.ShouldBe("Contoso");
    boundBrandOptions.EffectiveThemeColor.ShouldBe("#123456");

    string tokens = ReadRepoFile(TokensCssPath);
    TokenBlock(tokens, ":root")["--twe-background"].ShouldBe(BrandOptions.DefaultBackgroundColor);
    return Task.CompletedTask;
  }

  public static Task Render_Default_Tokens_That_Match_The_Fallback_Sheet()
  {
    string css = BrandStylesheet.Render(new BrandOptions());
    css.ShouldNotContain("<");

    string tokens = ReadRepoFile(TokensCssPath);
    Dictionary<string, string> light = TokenBlock(tokens, ":root");
    Dictionary<string, string> dark = TokenBlock(tokens, BrandStylesheet.DarkSelector);
    int declarations = 0;
    Dictionary<string, string>? block = null;
    foreach (string line in css.Split('\n'))
    {
      string declaration = line.Trim();
      if (declaration.Length == 0 || declaration == "}")
      {
        continue;
      }

      if (declaration == ":root {")
      {
        block = light;
        continue;
      }

      if (declaration == BrandStylesheet.DarkSelector + " {")
      {
        block = dark;
        continue;
      }

      block.ShouldNotBeNull(declaration);
      declaration.ShouldEndWith(";");
      int colon = declaration.IndexOf(':', StringComparison.Ordinal);
      string name = declaration[..colon];
      string value = declaration[(colon + 1)..^1].Trim();
      Resolve(name, block, light).ShouldBe(value, name);
      name.ShouldNotMatch(HuePattern);
      declarations++;
    }

    declarations.ShouldBe(typeof(BrandTokenOptions).GetProperties().Length + 1);
    return Task.CompletedTask;
  }

  public static Task Write_The_Dark_Role_Variants_In_The_Dark_Block()
  {
    BrandOptions brandOptions = new()
    {
      BrandTokenOptions = new BrandTokenOptions { PrimaryDark = "#ffd0a8", SecondaryDark = "#9fe7ff", HighlightDark = "#b8f28d" }
    };

    string css = BrandStylesheet.Render(brandOptions);
    int dark = css.IndexOf(BrandStylesheet.DarkSelector + " {", StringComparison.Ordinal);
    dark.ShouldBeGreaterThan(0);
    string darkBlock = css[dark..];
    darkBlock.ShouldContain("--twe-primary-text: #ffd0a8;");
    darkBlock.ShouldContain("--twe-secondary-text: #9fe7ff;");
    darkBlock.ShouldContain("--twe-highlight-text: #b8f28d;");
    css[..dark].ShouldNotContain("#ffd0a8");

    Dictionary<string, string> tokens = TokenBlock(ReadRepoFile(TokensCssPath), BrandStylesheet.DarkSelector);
    tokens["--twe-link"].ShouldBe("var(--twe-secondary-text)");
    tokens["--twe-accent-text"].ShouldBe("var(--twe-primary-text)");
    tokens["--twe-focus-ring"].ShouldBe("var(--twe-primary-text)");
    return Task.CompletedTask;
  }

  public static Task Round_Trip_Every_Property_Through_The_Brand_Document()
  {
    BrandOptions sampleBrandOptions = SampleBrand();
    BrandOptions defaultsBrandOptions = new();
    foreach (PropertyInfo propertyInfo in typeof(BrandOptions).GetProperties().Where(propertyInfo => propertyInfo.CanWrite))
    {
      if (propertyInfo.PropertyType == typeof(BrandTokenOptions))
      {
        foreach (PropertyInfo tokenPropertyInfo in typeof(BrandTokenOptions).GetProperties())
        {
          tokenPropertyInfo.GetValue(sampleBrandOptions.BrandTokenOptions).ShouldNotBe(tokenPropertyInfo.GetValue(defaultsBrandOptions.BrandTokenOptions), "SampleBrand must set Tokens." + tokenPropertyInfo.Name);
        }

        continue;
      }

      propertyInfo.GetValue(sampleBrandOptions).ShouldNotBe(propertyInfo.GetValue(defaultsBrandOptions), "SampleBrand must set " + propertyInfo.Name);
    }

    string document = BrandDocument.Render(sampleBrandOptions);
    document.ShouldStartWith("{\"" + BrandOptions.SectionName + "\":");

    ConfigurationBuilder configurationBuilder = new();
    configurationBuilder.AddJsonStream(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(document)));
    BrandOptions boundBrandOptions = new();
    configurationBuilder.Build().GetSection(BrandOptions.SectionName).Bind(boundBrandOptions);
    ShouldMatch(boundBrandOptions, sampleBrandOptions);
    return Task.CompletedTask;
  }

  public static Task Render_The_Manifest_From_The_Brand()
  {
    BrandOptions brandOptions = SampleBrand();
    using JsonDocument manifestJsonDocument = JsonDocument.Parse(WebManifest.Render(brandOptions));
    JsonElement root = manifestJsonDocument.RootElement;
    root.GetProperty("name").GetString().ShouldBe("Northwind Traders");
    root.GetProperty("short_name").GetString().ShouldBe("Northwind Traders");
    root.GetProperty("theme_color").GetString().ShouldBe("#0b6e4f");
    root.GetProperty("background_color").GetString().ShouldBe("#fdfcf7");
    JsonElement icons = root.GetProperty("icons");
    icons.GetArrayLength().ShouldBe(2);
    icons[0].GetProperty("src").GetString().ShouldBe("images/brand/icon-512.png");
    icons[0].GetProperty("sizes").GetString().ShouldBe("512x512");
    icons[0].GetProperty("type").GetString().ShouldBe("image/png");
    icons[1].GetProperty("src").GetString().ShouldBe("images/brand/icon-192.svg");
    icons[1].GetProperty("type").GetString().ShouldBe("image/svg+xml");

    using JsonDocument fallbackJsonDocument = JsonDocument.Parse(WebManifest.Render(new BrandOptions { SeedColor = "#abc" }));
    fallbackJsonDocument.RootElement.GetProperty("theme_color").GetString().ShouldBe("#abc");
    fallbackJsonDocument.RootElement.GetProperty("background_color").GetString().ShouldBe(BrandOptions.DefaultBackgroundColor);
    return Task.CompletedTask;
  }

  public static Task Render_A_Custom_Token_And_Logo_Height_And_Refuse_A_Non_Hex()
  {
    BrandOptions brandOptions = new()
    {
      LogoHeight = 64,
      BrandTokenOptions = new BrandTokenOptions { Primary = "#abcdef" }
    };

    string css = BrandStylesheet.Render(brandOptions);
    css.ShouldContain("--twe-primary: #abcdef;");
    css.ShouldContain("--twe-logo-height: 64px;");
    css.ShouldContain("--twe-secondary: #0085b2;");
    css.ShouldNotContain("--twe-purple");

    Should.Throw<InvalidOperationException>(() => BrandStylesheet.Render(new BrandOptions
    {
      BrandTokenOptions = new BrandTokenOptions { Primary = "nope" }
    }));
    return Task.CompletedTask;
  }

  public static Task Write_The_Fluent_Seed_And_Exact_Flag_Without_The_Product_Name()
  {
    BrandOptions brandOptions = new()
    {
      ProductName = "Northwind",
      SeedColor = " #112233 ",
      ExactRamp = true
    };

    string script = BrandThemeScript.Render(brandOptions);
    script.ShouldContain("existing.color = \"#112233\";");
    script.ShouldContain("existing.exact = true;");
    script.ShouldContain(BrandOptions.FluentThemeStorageKey);
    script.ShouldContain("existing.base = \"brand\";");
    script.ShouldNotContain("Northwind");
    script.ShouldNotContain("existing.mode = ");
    script.ShouldContain("existing.mode === \"dark\" || existing.mode === \"light\"");
    script.ShouldContain("(prefers-color-scheme: dark)");
    script.ShouldContain("document.body.setAttribute(\"data-theme\", stored || (osDark ? \"dark\" : \"light\"));");
    script.ShouldNotContain("<");

    string harmonized = BrandThemeScript.Render(new BrandOptions());
    harmonized.ShouldContain("existing.color = \"#55409c\";");
    harmonized.ShouldContain("existing.exact = false;");

    Should.Throw<InvalidOperationException>(() => BrandThemeScript.Render(new BrandOptions { SeedColor = "red" }));
    return Task.CompletedTask;
  }

  public static Task Revalidate_The_Sheet_With_A_Strong_ETag()
  {
    BrandStylesheet.Response firstResponse = BrandStylesheet.Respond(new BrandOptions(), ifNoneMatch: null);
    firstResponse.StatusCode.ShouldBe(200);
    firstResponse.Body.ShouldNotBeNull();
    firstResponse.Body.ShouldContain("--twe-primary: #55409c;");
    firstResponse.EntityTag.ShouldStartWith("\"");
    firstResponse.EntityTag.ShouldEndWith("\"");
    firstResponse.EntityTag.ShouldNotContain("W/");
    BrandStylesheet.Response.CacheControl.ShouldBe("no-cache");

    BrandStylesheet.Response againResponse = BrandStylesheet.Respond(new BrandOptions(), firstResponse.EntityTag);
    againResponse.StatusCode.ShouldBe(304);
    againResponse.Body.ShouldBeNull();
    againResponse.EntityTag.ShouldBe(firstResponse.EntityTag);

    BrandStylesheet.Response listedResponse = BrandStylesheet.Respond(new BrandOptions(), "\"other\", " + firstResponse.EntityTag);
    listedResponse.StatusCode.ShouldBe(304);

    BrandStylesheet.Response anyResponse = BrandStylesheet.Respond(new BrandOptions(), "*");
    anyResponse.StatusCode.ShouldBe(304);

    BrandStylesheet.Response weakResponse = BrandStylesheet.Respond(new BrandOptions(), "W/" + firstResponse.EntityTag);
    weakResponse.StatusCode.ShouldBe(304);
    weakResponse.Body.ShouldBeNull();
    weakResponse.EntityTag.ShouldBe(firstResponse.EntityTag);

    BrandStylesheet.Response weakListedResponse = BrandStylesheet.Respond
    (
      new BrandOptions(),
      "\"other\", W/" + firstResponse.EntityTag
    );
    weakListedResponse.StatusCode.ShouldBe(304);
    weakListedResponse.Body.ShouldBeNull();

    BrandStylesheet.Response weakOtherResponse = BrandStylesheet.Respond(new BrandOptions(), "W/\"other\"");
    weakOtherResponse.StatusCode.ShouldBe(200);

    BrandOptions customBrandOptions = new() { BrandTokenOptions = new BrandTokenOptions { Primary = "#abcdef" } };
    BrandStylesheet.Response changedResponse = BrandStylesheet.Respond(customBrandOptions, firstResponse.EntityTag);
    changedResponse.StatusCode.ShouldBe(200);
    changedResponse.EntityTag.ShouldNotBe(firstResponse.EntityTag);
    return Task.CompletedTask;
  }

  private static string RepoRoot()
  {
    string? directory = AppContext.BaseDirectory;
    while (directory is not null && !File.Exists(Path.Combine(directory, "timewarp-architecture.slnx")))
    {
      directory = Path.GetDirectoryName(directory);
    }

    directory.ShouldNotBeNull();
    return directory;
  }

  private static string ReadRepoFile(string relativePath) =>
    File.ReadAllText(Path.Combine(RepoRoot(), relativePath));

  private static Dictionary<string, string> TokenBlock(string css, string selector)
  {
    int open = css.IndexOf(selector + " {", StringComparison.Ordinal);
    open.ShouldBeGreaterThanOrEqualTo(0, selector);
    int close = css.IndexOf("\n}", open, StringComparison.Ordinal);
    Dictionary<string, string> declarations = new(StringComparer.Ordinal);
    foreach (string line in css[open..close].Split('\n'))
    {
      string text = line.Trim();
      if (!text.StartsWith("--", StringComparison.Ordinal) || text[^1] != ';')
      {
        continue;
      }

      int colon = text.IndexOf(':', StringComparison.Ordinal);
      if (colon > 0)
      {
        declarations[text[..colon]] = text[(colon + 1)..^1].Trim();
      }
    }

    return declarations;
  }

  private static string Resolve(string name, Dictionary<string, string> block, Dictionary<string, string> light)
  {
    string? value = block.TryGetValue(name, out string? own) ? own : light.GetValueOrDefault(name);
    value.ShouldNotBeNull(name + " is not declared in tokens.css");
    bool bareReference = value.StartsWith("var(--", StringComparison.Ordinal)
      && value[^1] == ')'
      && !value.Contains(',', StringComparison.Ordinal);
    return bareReference ? Resolve(value[4..^1], block, light) : value;
  }

  private static BrandOptions SampleBrand() =>
    new()
    {
      ProductName = "Northwind Traders",
      LogoSrc = "images/brand/northwind-logo.svg",
      LogoSrcDark = "images/brand/northwind-logo-dark.svg",
      LogoAlt = "Northwind Traders logo",
      LogoWidth = 180,
      LogoHeight = 40,
      SeedColor = "#0b6e4f",
      ExactRamp = true,
      FaviconSrc = "images/brand/favicon.svg",
      AppleTouchIconSrc = "images/brand/apple-touch-icon.png",
      Icon192Src = "images/brand/icon-192.svg",
      Icon512Src = "images/brand/icon-512.png",
      OgImageSrc = "images/brand/og-image.png",
      ThemeColor = "#0b6e4f",
      BackgroundColor = "#fdfcf7",
      BrandTokenOptions = new BrandTokenOptions
      {
        Primary = "#0b6e4f",
        PrimaryHover = "#11865f",
        PrimaryActive = "#06492f",
        PrimarySoft = "#a7e3c8",
        OnPrimary = "#fffffe",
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
      }
    };

  private static void ShouldMatch(BrandOptions actualBrandOptions, BrandOptions expectedBrandOptions)
  {
    foreach (PropertyInfo propertyInfo in typeof(BrandOptions).GetProperties().Where(propertyInfo => propertyInfo.CanWrite))
    {
      object? actualValue = propertyInfo.GetValue(actualBrandOptions);
      object? expectedValue = propertyInfo.GetValue(expectedBrandOptions);
      if (actualValue is BrandTokenOptions actualBrandTokenOptions && expectedValue is BrandTokenOptions expectedBrandTokenOptions)
      {
        ShouldMatchTokens(actualBrandTokenOptions, expectedBrandTokenOptions);
        continue;
      }

      actualValue.ShouldBe(expectedValue, propertyInfo.Name);
    }
  }

  private static void ShouldMatchTokens(BrandTokenOptions actualBrandTokenOptions, BrandTokenOptions expectedBrandTokenOptions)
  {
    foreach (PropertyInfo propertyInfo in typeof(BrandTokenOptions).GetProperties())
    {
      propertyInfo.GetValue(actualBrandTokenOptions).ShouldBe(propertyInfo.GetValue(expectedBrandTokenOptions), propertyInfo.Name);
    }
  }
}
