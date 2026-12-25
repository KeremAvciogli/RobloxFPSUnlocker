<p align="center"><img src="docs/logo.png" width="96" alt="FPS Unlocker logo"></p>

# FPS Unlocker for Roblox

Roblox'un FPS sınırını tek düğmeyle kaldıran ya da istediğin değere ayarlayan küçük bir Windows uygulaması.
A small Windows app that removes Roblox's FPS limit, or sets it to the value you want, with one switch.

**İndir / Download:** [FpsUnlocker.exe (latest release)](../../releases/latest) — Windows 10/11, 64-bit, kurulum gerekmez / no install

<p align="center">
  <img src="docs/screenshot-tr.png" width="380" alt="FPS Unlocker, Türkçe arayüz">
  <img src="docs/screenshot-en.png" width="380" alt="FPS Unlocker, English interface">
</p>

## Kullanım (TR)
1. [Releases](../../releases/latest) sayfasından `FpsUnlocker.exe`'yi indir ve aç.
2. **Sınırsız FPS**'i aç ya da kaydırıcıyla veya hazır düğmelerle bir sınır seç.
3. **Uygula**'ya bas. Roblox açıksa düğme **Roblox'u kapat ve uygula** olur ve oyunu kapatır.
4. Roblox'u aç. Oyunda **Shift+F5** ile FPS'i görebilirsin.

**Ayarı kilitle:** Roblox'un sınırı geri değiştirmesini engeller. 240 FPS'in üstünde kendiliğinden açılır. Açıkken ses ve hassasiyet gibi oyun içi ayarlar da kaydedilmez; kilidi kapatıp **Uygula**'ya basınca yeniden kaydedilir.

## Usage (EN)
1. Download `FpsUnlocker.exe` from [Releases](../../releases/latest) and open it. The interface is Turkish on Turkish Windows and English everywhere else.
2. Turn on **Unlimited FPS**, or pick a limit with the slider or the preset buttons.
3. Press **Apply**. If Roblox is open, the button reads **Close Roblox and apply** and closes the game.
4. Open Roblox. Press **Shift+F5** in a game to see the FPS.

**Lock the setting:** stops Roblox from changing the limit back. It turns on by itself above 240 FPS. While it is on, in-game settings such as volume and sensitivity are not saved either; turn it off and press **Apply** to save them again.

## Nasıl çalışır? / How it works
- `%LOCALAPPDATA%\Roblox\GlobalBasicSettings_*.xml` dosyasındaki `FramerateCap` değerini değiştirir. Önceki hâli yanına `.fpsyedek` uzantısıyla yedekler. Kilit, dosyayı salt okunur yapar.
- Oyunun belleğine ve dosyalarına dokunmaz, FFlag kullanmaz, internete bağlanmaz, yönetici izni istemez.
- It changes `FramerateCap` in `%LOCALAPPDATA%\Roblox\GlobalBasicSettings_*.xml` and keeps the previous version next to it as `.fpsyedek`. The lock makes the file read-only.
- It does not touch the game's memory or files, uses no FFlags, makes no network connections and needs no admin rights.

## Sınırlar / Limitations
- Roblox resmî olarak en çok 240 FPS'i destekler. Üstü, Roblox sürümüne göre çalışmayabilir ve bir güncellemeyle kapanabilir.
- FPS'i ekran kartı sürücüsündeki kare sınırı, V-Sync ya da bilgisayarın gücü de sınırlayabilir.
- Ayar dosyası bulunamazsa Roblox'ta **Maximum Frame Rate** ayarını bir kez değiştirip oyunu kapat.
- Uygulama imzasız olduğu için Windows SmartScreen ilk açılışta uyarabilir: **Ek bilgi → Yine de çalıştır**.
- Roblox officially supports up to 240 FPS. Higher values may not work on every Roblox version, and an update can disable them.
- A frame limit in the graphics driver, V-Sync or the PC itself can also hold the FPS back.
- If the setting is not found, change **Maximum Frame Rate** once in Roblox and close the game.
- The app is not code-signed, so Windows SmartScreen may warn on first run: **More info → Run anyway**.

## Derleme / Build
`build.cmd` dosyasını çalıştır; Windows ile gelen C# derleyicisini kullanır, başka bir şey kurman gerekmez.
Run `build.cmd`; it uses the C# compiler that ships with Windows, nothing else to install.

## Lisans / License
[MIT](LICENSE). Bu proje Roblox Corporation ile bağlantılı değildir. / Not affiliated with Roblox Corporation.
