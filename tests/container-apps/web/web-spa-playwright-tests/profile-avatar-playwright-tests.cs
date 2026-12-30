#region Purpose
// Browser proof that /Profile rejects a bad avatar, shows a custom one in the shell, and resets it.
#endregion

#region Design
// Not a Jaribu runfile. The host is in-memory. The uploaded PNG is a real solid square so the
// page can paint it. The GIF bytes are named like a PNG; the shared checker refuses them
// before any request. The page avatar's src is checked after upload and after reset, not only the
// shell card's. CI runs this file with the Playwright suite.
// Task 594: the avatar's gap read an undeclared token and computed to 0, so the space from the
// avatar's right edge to the requirements line is measured, and must be --twe-space-3 (12px).
#endregion

namespace ProfileAvatarPlaywright_;

using ProfileAvatarRules = TimeWarp.Architecture.Features.Profiles.ProfileAvatarRules;

internal class ProfileAvatar_Given_Wasm
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ProfileAvatar_Given_Wasm>();

  public static async Task Upload_prompt_and_reset_update_the_page_and_the_shell()
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync();
    hostGraph.WebTestServerApplication.ShouldNotBeNull();

    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
      Locale = "en-US",
      Permissions = ["clipboard-read", "clipboard-write"],
    });
    IPage page = await browserContext.NewPageAsync();
    await DrawerCloseAsserts.SignInWithNewPasskeyAsync(page, browserContext);
    await PlaywrightPageLoad.GotoAsync(page, "/Profile");

    await Assertions.Expect(page.Locator("[data-qa=ProfileDisplayName] input")).ToHaveValueAsync(
      ProfileEditPlaywright_.ProfileEdit_Given_Wasm.GeneratedName(),
      new LocatorAssertionsToHaveValueOptions { Timeout = 30_000 });
    ILocator requirementsLocator = page.Locator("[data-qa=ProfileAvatarRequirements]");
    await Assertions.Expect(requirementsLocator).ToContainTextAsync(ProfileAvatarRules.SizeLimitPhrase, new LocatorAssertionsToContainTextOptions { Timeout = 30_000 });
    await Assertions.Expect(page.Locator("[data-qa=ProfileAvatarReset]")).ToHaveCountAsync(0);
    double avatarGap = await page.EvaluateAsync<double>(
      "() => document.querySelector('[data-qa=ProfileAvatarRequirements]').getBoundingClientRect().left"
      + " - document.querySelector('[data-qa=ProfileAvatar]').getBoundingClientRect().right");
    avatarGap.ShouldBeGreaterThanOrEqualTo(12, "space between the profile avatar and its controls");

    await page.Locator("[data-qa=ProfileAvatarFile] input[type=file], input[type=file]").First.SetInputFilesAsync(new FilePayload
    {
      Name = "avatar.png",
      MimeType = "image/png",
      Buffer = Encoding.ASCII.GetBytes("GIF89a"),
    });
    await Assertions.Expect(page.Locator("[data-qa=ProfileAvatarError]")).ToContainTextAsync("GIF");
    await Assertions.Expect(page.Locator("[data-qa=ShellUserCard] img[src*='profile/avatar']")).ToHaveCountAsync(0);

    await page.Locator("input[type=file]").First.SetInputFilesAsync(new FilePayload
    {
      Name = "avatar.png",
      MimeType = "image/png",
      Buffer = SolidPng(128, 0xE8, 0x6A, 0x17),
    });
    await Assertions.Expect(page.Locator("[data-qa=ShellUserCard] img[src*='/api/users/current/profile/avatar']")).ToBeVisibleAsync(
      new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
    await Assertions.Expect(ProfileAvatarImage(page, "src*='/api/users/current/profile/avatar'")).ToBeVisibleAsync();
    await Assertions.Expect(page.Locator("[data-qa=ProfileAvatarReset]")).ToBeVisibleAsync();

    await page.Locator("[data-qa=ProfileAvatarPrompt] summary").ClickAsync();
    await Assertions.Expect(page.Locator("[data-qa=ProfileAvatarPrompt]")).ToContainTextAsync("EXIF");
    await page.Locator("[data-qa=ProfileAvatarCopy]").ClickAsync();
    await Assertions.Expect(page.Locator("[data-qa=ProfileAvatarCopy]")).ToContainTextAsync("Copied");
    string copied = await page.EvaluateAsync<string>("navigator.clipboard.readText()");
    copied.ShouldContain("Strip all EXIF");

    await page.Locator("[data-qa=ProfileAvatarReset]").ClickAsync();
    await Assertions.Expect(page.Locator("[data-qa=ShellUserCard] img[src^='data:image/svg']")).ToBeVisibleAsync(
      new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
    await Assertions.Expect(ProfileAvatarImage(page, "src^='data:image/svg'")).ToBeVisibleAsync();
    await Assertions.Expect(ProfileAvatarImage(page, "src*='/api/users/current/profile/avatar'")).ToHaveCountAsync(0);
    await Assertions.Expect(page.Locator("[data-qa=ProfileAvatarReset]")).ToHaveCountAsync(0);
  }

  private static ILocator ProfileAvatarImage(IPage page, string srcFilter) =>
    page.Locator($"[data-qa=ProfileAvatar] img[{srcFilter}], img[data-qa=ProfileAvatar][{srcFilter}]");

  private static byte[] SolidPng(int size, byte red, byte green, byte blue)
  {
    int stride = 1 + (size * 3);
    byte[] raw = new byte[stride * size];
    for (int y = 0; y < size; y++)
    {
      int row = y * stride;
      for (int x = 0; x < size; x++)
      {
        int pixel = row + 1 + (x * 3);
        raw[pixel] = red;
        raw[pixel + 1] = green;
        raw[pixel + 2] = blue;
      }
    }

    using MemoryStream zlibMemoryStream = new();
    zlibMemoryStream.WriteByte(0x78);
    zlibMemoryStream.WriteByte(0x9C);
    using (DeflateStream deflateStream = new(zlibMemoryStream, CompressionLevel.SmallestSize, leaveOpen: true))
    {
      deflateStream.Write(raw);
    }

    uint adlerA = 1;
    uint adlerB = 0;
    foreach (byte value in raw)
    {
      adlerA = (adlerA + value) % 65521;
      adlerB = (adlerB + adlerA) % 65521;
    }

    Span<byte> adler = stackalloc byte[4];
    BinaryPrimitives.WriteUInt32BigEndian(adler, (adlerB << 16) | adlerA);
    zlibMemoryStream.Write(adler);

    byte[] ihdr = new byte[13];
    BinaryPrimitives.WriteInt32BigEndian(ihdr, size);
    BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4), size);
    ihdr[8] = 8;
    ihdr[9] = 2;
    byte[] signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    return
    [
      .. signature,
      .. Chunk("IHDR"u8, ihdr),
      .. Chunk("IDAT"u8, zlibMemoryStream.ToArray()),
      .. Chunk("IEND"u8, []),
    ];
  }

  private static byte[] Chunk(ReadOnlySpan<byte> type, byte[] data)
  {
    byte[] signed = new byte[type.Length + data.Length];
    type.CopyTo(signed);
    data.CopyTo(signed.AsSpan(type.Length));
    uint crc = 0xFFFF_FFFF;
    foreach (byte value in signed)
    {
      crc ^= value;
      for (int bit = 0; bit < 8; bit++)
      {
        crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB8_8320 : crc >> 1;
      }
    }

    crc = ~crc;
    byte[] chunk = new byte[4 + signed.Length + 4];
    BinaryPrimitives.WriteInt32BigEndian(chunk, data.Length);
    signed.CopyTo(chunk.AsSpan(4));
    BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(4 + signed.Length), crc);
    return chunk;
  }
}
