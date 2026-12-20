# PulsePing v1.5.0 භාවිත මාර්ගෝපදේශය (සිංහල)

යාවත්කාලීන කළේ: 2026 දෙසැම්බර් 20 · [English version](USER_GUIDE.md)

## PulsePing යනු කුමක්ද?

PulsePing කියන්නේ ඔබේ internet connection එක නිදාගන්න නොදී, ඒකේ තත්ත්වය live පෙන්වන නොමිලේ ලැබෙන open-source app එකක්. Windows වල මේක 200 KB ට අඩු portable `.exe` එකක්; Mac වල menu bar icon එකක් තියෙන window app එකක්; Linux වල (සහ Mac වලත්) `pulseping` කියන terminal command එකක්. Ads නැහැ, telemetry නැහැ.

**ප්‍රශ්නය.** Connection එක තත්පර කිහිපයක් idle වුණාම Wi-Fi adapters සහ 4G/5G modems (phone hotspot, USB dongle ඇතුළුව) power-saving mode එකට යනවා. ඊළඟ packet එක යන්න radio එක ආයේ wake වෙනකම් ඉන්න වෙනවා. ඒක game එකක lag spike එකක් විදිහට, නැත්නම් call එකක freeze එකක් විදිහට ඔබට දැනෙනවා.

**PulsePing කරන දේ.** තත්පර කිහිපයකට සැරයක් ඔබ තෝරන server එකකට පොඩි probe එකක් (1 KB ට අඩු) යවනවා. ඒ නිසා link එක කවදාවත් idle වෙන්නේ නැහැ. ඒ එක්කම ඔබේ router එකටත් ping කරලා latency, jitter, packet loss සහ සරල තීරණයක් (Stable, Spiky හෝ Unstable) පෙන්වනවා.

මේක ඔබේ games හෝ වෙනත් apps වලට අත තියන්නේ නැහැ, admin rights නැතුවම run වෙනවා. කවදාවත් වෙනස් කරන එකම setting එක Wi-Fi power saving, ඒකත් ඔබ ඒ switch එක ක්ලික් කළොත් විතරයි. Source code සහ releases: [github.com/Chathuranga97lj/pulseping](https://github.com/Chathuranga97lj/pulseping)

## v1.5.0 හි අලුත් දේ

Version 1.5.0 එකෙන් PulsePing Mac වලට ආවා: window app එකක් විදිහටත්, `pulseping` command එක විදිහටත්.

| කොටස | වෙනස් වුණු දේ |
| --- | --- |
| Mac app | macOS 12 හෝ ඊට පස්සේ (Apple Silicon සහ Intel) වලට window app එකක්: live graph, stats, verdict, diagnosis, පාට වෙනස් වෙන menu bar icon එකක්, mini view එකක් සහ drop notifications. [Mac වල PulsePing](#mac-වල-pulseping) බලන්න. |
| Mac command | `pulseping` terminal command එක දැන් macOS වලත් run වෙනවා, ඕනේ නම් background agent එකක් එක්ක. |
| Drop alerts | Connection එක නැති වුණාම හේතුව කියනවා: computer එකේ network එක නැති වුණාද, router එක පිළිතුරු දෙන්නේ නැද්ද, නැත්නම් router එක හරි නිසා ප්‍රශ්නය ISP එකේද. |
| Notifications | `--notify` එකෙන් drops සහ recoveries වලට desktop notification එකක් එනවා (Mac සහ Linux). Mac app එකේ ඒක built-in. |

**Mac users ට දැනගන්න:** app එක තවම notarize කරලා නැති නිසා පළමු වතාවට macOS එක block කරනවා. ඒකට අවසර දෙන හැටි [Mac එකේ පළමු වතාවට open කිරීම](#mac-එකේ-පළමු-වතාවට-open-කිරීම) එකේ තියෙනවා.

Version 1.4.0 එකෙන් Linux version එක, Windows වල one-click Wi-Fi power saving switch එක, සහ සිංහල/දෙමළ ආවා. Version 1.3.0 එකෙන් light theme එක, adapter picker එක සහ හැම release එකකම SHA-256 checksums ආවා.

## Install කිරීම සහ පළමු වතාවට run කිරීම

Windows වල PulsePing ට ඕනේ Windows 10 හෝ 11 විතරයි. Install කරන්න දෙයක් නැහැ. Mac සඳහා [Mac වල PulsePing](#mac-වල-pulseping), Linux සඳහා [Linux වල PulsePing](#linux-වල-pulseping) බලන්න.

1. [Releases page](https://github.com/Chathuranga97lj/pulseping/releases) එකට ගිහින් අලුත්ම release එකෙන් `PulsePing.exe` download කරන්න.
2. අනිවාර්ය නැහැ, හැබැයි හොඳයි: download එක ඇත්ත එකද කියලා check කරන්න. File එක save කරපු folder එකේ command prompt එකක් open කරලා `certutil -hashfile PulsePing.exe SHA256` run කරන්න. එන අගය release page එකේ තියෙන SHA-256 එකට සමාන වෙන්න ඕනේ.
3. `PulsePing.exe` double-click කරන්න. Windows SmartScreen warning එකක් ආවොත් **More info** → **Run anyway** ක්ලික් කරන්න. මේ warning එක එන්නේ app එක තවම code-sign කරලා නැති නිසා, වැරැද්දක් නිසා නෙවෙයි.
4. `.exe` එක ඔබ කැමති තැනක තියන්න, උදාහරණයක් විදිහට `Documents\PulsePing`. පස්සේ තැන මාරු කළත් "Start with Windows" තනියම හදාගන්නවා.

Settings automatically save වෙන්නේ `%APPDATA%\PulsePing\settings.ini` එකේ. මුල ඉඳන් පටන් ගන්න ඕනේ නම් PulsePing close කරලා ඒ file එක delete කරන්න.

## ඉක්මන් ආරම්භය

පියවර පහකින් විනාඩියකට අඩු කාලයකින් stable connection එකක් හදාගන්න පුළුවන්.

1. **Target එකක් තෝරන්න.** Google, Google DNS (8.8.8.8) හෝ Cloudflare (1.1.1.1) හැමෝටම වගේ හරියනවා.
2. **Mode එකක් තෝරන්න.** HTTP HEAD (default) ඕනෑම තැනක වැඩ කරනවා. ICMP Ping එකේ අඩුම data ප්‍රමාණය යන්නේ; ICMP එකේ failures විතරක් පෙන්වනවා නම් (සමහර networks ICMP block කරනවා) TCP Connect පාවිච්චි කරන්න.
3. **Interval එක දාන්න.** තත්පර 5 ක් බොහෝ connections නිදාගන්න නොදී තියාගන්න ඇති. Game ගහද්දි තත්පර 1 ක් දාන්න.
4. **Start ක්ලික් කරන්න.** මුල් probes කිහිපය යනකම් status pill එකේ Measuring… පෙන්වලා, ඊට පස්සේ Stable, Spiky හෝ Unstable පෙන්වනවා.
5. **Minimise කරන්න.** **Minimize to tray on close** on නම් window එක close කළාම PulsePing tray එකේ දිගටම run වෙනවා. හැම login එකකදීම ඕනේ නම් **Start with Windows** on කරන්න.

## විශේෂාංග මාර්ගෝපදේශය

ප්‍රධාන window එකේ header bar එකක්, settings card එකක්, live stats, graph එකක් සහ activity log එකක් තියෙනවා. උඩ ඉඳන් පහළට එකින් එක පහතින්.

### Targets

Target list එකෙන් probes යවන තැන තෝරනවා. ඔබට ළඟ, විශ්වාසවන්ත එකක් තෝරන්න. Target එකෙන් ඔබේ game හෝ browsing traffic වෙනස් වෙන්නේ නැහැ.

| කාණ්ඩය | Targets | හොඳ |
| --- | --- | --- |
| Global | Google (default), Cloudflare 1.1.1.1, Google DNS 8.8.8.8, YouTube, Fast.com | සාමාන්‍ය keep-alive, ඕනෑම රටක |
| Valorant (est.) | AWS Mumbai, Singapore, Bahrain, Hong Kong, Tokyo, Frankfurt | Game region latency ගැන දළ අදහසක් |
| Sri Lanka | Hutch, Dialog, SLT-Mobitel, Airtel | Probes ඔබේ SIM එකේ හෝ router එකේ operator network එක ඇතුළේම තියාගන්න |
| Custom URL 1–3 | ඔබ type කරන ඕනෑම address එකක්: `example.com`, `https://site.com`, IP එකක්, හෝ `host:port` | ඔබේම server එකක්, game server IP එකක් |

Custom target එකක් පාවිච්චි කරන්න **Custom URL 1** තෝරලා, ඒ ළඟ තියෙන box එකේ address එක type කරලා **Enter** ඔබන්න. Custom addresses තුනම automatically save වෙනවා.

### Probe modes

| Mode | යවන දේ | තත්පර 5 ට පැයකට data | පාවිච්චි කරන්න |
| --- | --- | --- | --- |
| ICMP Ping | සාමාන්‍ය ping packet එකක් | 0.1 MB පමණ | අඩුම data, ඇත්ත ping times; game servers වලට හොඳම |
| TCP Connect | Connection එකක් open කරලා close කරනවා (default port 443) | 0.25 MB පමණ | ICMP block නම්, උදා: සමහර hotspots, office networks |
| HTTP HEAD (default) | පොඩි web request එකක්, headers විතරයි | 0.7–1.4 MB පමණ | ඕනෑම network එකක වැඩ කරනවා, VPN හෝ proxy පිටිපස්සේ වුණත් |

HTTP mode එක proxy errors (407, 502, 504) failures විදිහට ගණන් ගන්නවා. ඒ නිසා ping එකකට අහුවෙන්නේ නැති captive portals සහ කැඩුණු proxies අල්ලගන්නවා.

### Interval

Interval කියන්නේ probes අතර කාලය, තත්පර 0.5 සිට 60 දක්වා. අඩු interval එකකින් spikes වැඩිපුර අල්ලගන්නවා, හැබැයි data වැඩියෙන් යනවා. බොහෝ power-saving පටන් ගන්නේ තත්පර 10 ක් පමණ නිහඬව තිබුණාම. ඒ නිසා තත්පර 5 හෝ ඊට අඩු ඕනෑම අගයක් link එක wake කරලා තියනවා.

### Status pill සහ diagnosis

Header එකේ pill එකෙන් සමස්ත rating එක පෙන්වනවා. හේතුව දැනගන්න mouse එක උඩින් තියන්න.

- **Stable**: jitter අඩුයි, loss නැහැ, spikes ටිකයි.
- **Spiky**: බොහෝ දුරට හරි, හැබැයි සමහර probes spike threshold එකට (default 80 ms) වඩා වැඩියි.
- **Unstable**: packet loss හෝ නිතර ලොකු spikes.

Stats යට තියෙන diagnosis line එක ඔබේ router එකයි internet target එකයි සංසන්දනය කරනවා. Router එකත් slow නම් ප්‍රශ්නය ඔබේ Wi-Fi එකේ හෝ local network එකේ. Target එක විතරක් slow නම් ප්‍රශ්නය ඔබේ ISP එකේ හෝ ඊට එහා route එකේ.

### Live stats

හැම stat එකක්ම ගණන් කරන්නේ අන්තිම probes 120 න්. ඕනෑම tile එකක් උඩින් mouse එක තිබ්බොත් විස්තරයක් පෙන්වනවා.

| Stat | තේරුම |
| --- | --- |
| Last | අන්තිම probe එකේ latency |
| Average | අන්තිම probes 120 හි සාමාන්‍ය latency |
| P95 | Probes වලින් 95% ක් මීට වඩා වේගවත්; උපරිම අගයට වඩා හොඳ "සාමාන්‍ය නරකම" අගයක් |
| Jitter | Probe එකෙන් probe එකට latency කොච්චර වෙනස් වෙනවද; 10 ms ට අඩු නම් games සහ calls වලට smooth |
| Spikes | Threshold එකට වඩා වැඩි probes, "18 න් 3" විදිහට |
| Loss | Fail වුණු probes ප්‍රතිශතය |

### Graph

Graph එකෙන් අන්තිම probes 120 පෙන්වනවා. කාල axis එක ඒක කොච්චර කාලයක් ද (උදා: තත්පර 5 interval එකකට "10 min ago") සිට "now" දක්වා. ප්‍රධාන line එක target එක, දෙවෙනි line එක ඔබේ router එක. Dashed line එකෙන් spike threshold එක පෙන්වනවා. Fail වුණු probes රතු පාටින් ලකුණු කරනවා.

### Router probe

**Router probe** box එක tick කරලා නම් (default on) PulsePing හැම probe එකකදීම ඔබේ default gateway එකටත් ping කරනවා. Diagnosis line එකයි graph එකේ router line එකයි වැඩ කරන්නේ මේකෙන්. Network එක මාරු කළාම router එක automatically ආයේ හොයාගන්නවා.

### Adapter picker

Header එකේ **Adapter** ක්ලික් කරලා probes යවන network connection එක තෝරන්න: Wi-Fi, Ethernet, USB 4G dongle, phone hotspot හෝ VPN adapter. **Automatic** කියන්නේ Windows එකේ සාමාන්‍ය route එක. PC එකේ connections දෙකක් තියෙද්දි එක specific එකක් wake කරලා තියාගන්න මේක ප්‍රයෝජනවත්.

### Wi-Fi power saving switch

Lag spikes එන්න ගොඩක් වෙලාවට හේතුව Wi-Fi power saving, ඒ නිසා PulsePing එකට ඒක ඔබ වෙනුවෙන් off කරන්න පුළුවන්. **Adapter** menu එක open කරන්න: ඒකේ අන්තිම කොටසේ power saving on ද කියලා පෙන්වනවා, උදා: *Wi-Fi power saving: on (adapter)*.

- **Turn off Wi-Fi power saving** ක්ලික් කළාම power plan එකේ Wireless Adapter setting එක Maximum Performance කරනවා (charge වෙද්දි සහ battery එකේදී), ඒ වගේම ඔබේ Wi-Fi adapter එකේ Device Manager එකේ *Allow the computer to turn off this device to save power* untick කරනවා. Device Manager කොටසට admin rights ඕනේ නිසා Windows එක සැරයක් අහනවා. No කිව්වොත් ඒ කොටස තිබුණු විදිහටම තියෙනවා.
- **Restore Wi-Fi power saving** කලින් තිබුණු දේම ආපහු දානවා. ඔබ කලින්ම off කරලා තිබුණු දේවල් වලට අත තියන්නේ නැහැ.

මේ options පේන්නේ Wi-Fi තියෙන PC වල විතරයි. Laptop එකක power saving off කළාම battery එක ටිකක් වැඩිපුර යනවා.

### Theme

**Theme** ක්ලික් කරලා **System**, **Light** හෝ **Dark** තෝරන්න. System තේරුවොත් Windows settings එකේ වෙනස් කරද්දිම app එකත් live මාරු වෙනවා.

### Language

Header එකේ **Language** ක්ලික් කරලා **English**, **සිංහල** හෝ **தமிழ்** තෝරලා PulsePing restart කරන්න. තවම translate නොකරපු labels English වලින්ම තියෙනවා. Activity log එකයි CSV exports වලයි හැම වෙලේම English, ඒ නිසා share කරන්න ලේසියි.

### Mini View

**Mini** ක්ලික් කළාම හැම වෙලේම උඩින්ම තියෙන පොඩි overlay එකක් එනවා: ping, target, jitter, loss, router ping සහ පොඩි live graph එකක්. ඕනෑම තැනකට drag කරන්න පුළුවන්, screen edges වලට snap වෙනවා, game එකෙන් focus එක ගන්නේ නැහැ (borderless හෝ windowed mode games උඩින් පේනවා). ප්‍රධාන window එක open කරන්න double-click, start/stop කරන්න right-click, close කරන්න × හෝ **Mini** button එක.

### Regions

**Regions** ක්ලික් කරලා Valorant ප්‍රදේශවල AWS regions කිහිපයක් එකවර test කරන්න. ප්‍රතිඵල rank කරලා, වේගවත්ම එකට **Best** tag එක දෙනවා. මේවා Riot servers ළඟ තියෙන AWS endpoints වලින් ගන්න ඇස්තමේන්තු, Riot ගේම servers නෙවෙයි. ඒ නිසා මඟපෙන්වීමක් විදිහට ගන්න.

### Activity log

හැම probe එකක්ම වෙලාව, target එක, ප්‍රතිඵලය සහ latency එක්ක log වෙනවා. Fail වුණු probes රතු පාට පේළි. Log එක copy කරන්න **Copy**, spreadsheet එකකට save කරන්න **Export CSV**, හිස් කරන්න **Clear**.

### Tray, alerts සහ options

- **Tray icon**: probes සාර්ථක නම් කොළ, fail නම් රතු. Left-click කළාම window එක open වෙනවා; Open, Start/Stop, ඉක්මන් **Target** මාරුව සහ Exit සඳහා right-click කරන්න.
- **Alerts**: Probes 3 ක් පිටිපස්සට fail වුණාම, ආයේ connection එක ආවමත් tray notification එකක්.
- **Start with Windows**: Login වෙද්දි PulsePing tray එකට minimise කරලා start කරනවා.
- **Keep PC awake while running**: PulsePing ping කරනකම් Windows sleep වෙන්න දෙන්නේ නැහැ.
- **Start pinging when the app opens** සහ **Minimize to tray on close**: එක සැරයක් set කරලා අමතක කරන්න මේවා tick කරන්න.
- Sleep හෝ wake වුණාට පස්සේ connection එක ගැන තීරණය කරන්න කලින් PulsePing තත්පර 30 ක් ඉන්නවා. ඒ නිසා wake-up failures ගණන් ගන්නේ නැහැ.

### Command line

Scripts සහ ඉක්මන් checks සඳහා window එක open නොකර command prompt එකෙන් PulsePing run කරන්න:

```
PulsePing.exe --probe 8.8.8.8 --mode icmp --count 10 --interval 1000
PulsePing.exe --probe example.com:443 --mode tcp --count 5
PulsePing.exe --probe https://www.google.com --mode http --timeout 3000
```

Options: `--mode http|icmp|tcp` (default http), `--count` (default 4), `--interval` (ms, default 1000), `--timeout` (ms, default 3000), `--adapter`. Exit code 0 නම් හැම probe එකක්ම සාර්ථකයි, 1 නම් සමහර ඒවා fail වුණා, 2 නම් arguments වැරදියි.

## Mac වල PulsePing

Mac එකක (macOS 12 හෝ ඊට පස්සේ, Apple Silicon හෝ Intel) PulsePing app එක, `pulseping` terminal command එක, නැත්නම් දෙකම පාවිච්චි කරන්න පුළුවන්. දෙකටම .NET ඕනේ නැහැ.

**App එක install කිරීම**

1. [Releases page](https://github.com/Chathuranga97lj/pulseping/releases) එකෙන් Apple Silicon (M1 සහ ඊට පස්සේ) වලට `PulsePing-1.5.0-macOS-arm64.dmg`, Intel Mac එකකට `PulsePing-1.5.0-macOS-x64.dmg` download කරන්න. මොකක්ද ඔබේ Mac එක කියලා විශ්වාස නැත්නම්: Apple menu → About This Mac: "Chip: Apple M…" කියනවා නම් Apple Silicon.
2. `.dmg` එක open කරලා **PulsePing** එක **Applications** එකට drag කරන්න.

### Mac එකේ පළමු වතාවට open කිරීම

App එක sign කරලා තියෙනවා, හැබැයි තවම notarize කරලා නැහැ (ඒකට ගෙවන Apple Developer account එකක් ඕනේ). ඒ නිසා පළමු වතාවට macOS එක block කරනවා:

- **macOS 15 (Sequoia) හෝ ඊට පස්සේ:** PulsePing එක සැරයක් open කරලා warning එක close කරන්න. **System Settings → Privacy & Security** එකට ගිහින් පහළට scroll කරලා **Open Anyway** ක්ලික් කරලා confirm කරන්න.
- **macOS 12 සිට 14 දක්වා:** Applications එකේ PulsePing එක right-click කරලා **Open** තෝරලා, ආයේ **Open** ක්ලික් කරන්න.

ඊට පස්සේ සාමාන්‍ය විදිහටම open වෙනවා. Terminal එකෙන් නම්: `xattr -dr com.apple.quarantine /Applications/PulsePing.app`.

**App එක පාවිච්චි කිරීම**

Window එකේ Windows app එකේ තියෙන Target, Mode සහ Interval තේරීම්ම තියෙනවා, ඒ එක්ක Start/Stop, stat tiles, diagnosis line එක, router එකත් එක්ක live graph එක, සහ Copy, Clear, **Export CSV** තියෙන activity log එක.

- **Menu bar icon:** connection එක අනුව කොළ, තැඹිලි හෝ රතු වෙනවා. ඒකේ menu එකේ දැනට ping එකයි verdict එකයි පෙන්වනවා, ඒ වගේම Open PulsePing, Start/Stop, Mini view සහ Exit තියෙනවා. Window එක close කළාම PulsePing menu bar එකේ දිගටම run වෙනවා; ඒ වෙනුවට quit වෙන්න ඕනේ නම් **Close to menu bar** off කරන්න.
- **Notifications:** **Notify on drops** on නම්, connection එක නැති වුණාමයි ආයේ ආවමයි macOS එකෙන් කියනවා, ඒ වගේම වරද Wi-Fi එකේද, router එකේද, ISP එකේද කියලත් කියනවා.
- **Mini view:** හැම වෙලේම උඩින් තියෙන පොඩි window එකක්, දැනට latency එකයි verdict එකයි එක්ක.
- **Options:** Keep Mac awake while running, Start pinging when the app opens, Start at login (menu bar එකේ open වෙනවා), English / සිංහල / தமிழ், සහ System / Light / Dark.

Settings save වෙන්නේ `~/Library/Application Support/PulsePing/settings.json` එකේ. Default interval එක තත්පර 5; තත්පර 0.5 සිට 10 දක්වා තෝරන්න පුළුවන්.

**Mac එකේ `pulseping` command එක**

`pulseping-osx-arm64.tar.gz` (Apple Silicon) හෝ `pulseping-osx-x64.tar.gz` (Intel) download කරලා:

```
tar xzf pulseping-osx-arm64.tar.gz
cd pulseping-osx-arm64
./install.sh              # නැත්නම් background එකේ run කරන්න ./install.sh --service
```

මේක පහළ තියෙන Linux version එක වගේමයි වැඩ කරන්නේ. `--notify` එකෙන් Mac notifications පෙන්වනවා, `./install.sh --service` එකෙන් login වෙද්දි start වෙලා drops, recoveries සහ summaries `~/Library/Logs/pulseping.log` එකට log කරන background agent එකක් දානවා. Log කරද්දි Mac එක sleep නොවී තියාගන්න `caffeinate -i pulseping …` විදිහට run කරන්න.

## Linux වල PulsePing

Linux වල PulsePing කියන්නේ `pulseping` කියන terminal command එක. Windows app එකේ තියෙන probes, rolling stats, verdict සහ router vs ISP diagnosis එකම මේකෙත් තියෙනවා. මේක තනි self-contained file එකක්, ඒ නිසා .NET හෝ Mono install කරන්න ඕනේ නැහැ.

**Install කිරීම**

1. [Releases page](https://github.com/Chathuranga97lj/pulseping/releases) එකෙන් සාමාන්‍ය PC වලට `pulseping-linux-x64.tar.gz`, Raspberry Pi හෝ වෙනත් ARM board එකකට `pulseping-linux-arm64.tar.gz` download කරන්න.
2. අනිවාර්ය නැහැ: `sha256sum -c pulseping-linux-x64.tar.gz.sha256` එකෙන් check කරන්න.
3. Unpack කරලා install කරන්න. Sudo ඕනේ නැහැ: ඒක යන්නේ `~/.local/bin` එකට.

```
tar xzf pulseping-linux-x64.tar.gz
cd pulseping-linux-x64
./install.sh              # නැත්නම් background එකේ run කරන්න ./install.sh --service
```

**පාවිච්චි කිරීම**

```
pulseping                        Google, තත්පර 5 කට සැරයක් HTTP HEAD, Ctrl+C දක්වා
pulseping 1.1.1.1 -m icmp        Cloudflare ට ping (අඩුම data)
pulseping hutch -m tcp -i 1      Hutch network එක, තත්පරෙන් තත්පරේ
pulseping -q --csv ~/ping.csv    CSV log එකක් එක්ක quiet keep-alive
pulseping --list                 හැම preset එකක්ම
```

හැම probe එකක්ම router ping එකත් එක්ක එක පේළියකින් පෙන්වනවා. Probes 12 කට සැරයක් Stable, Spiky හෝ Unstable verdict එකයි diagnosis එකයි එක්ක rolling stats පෙන්වනවා, Ctrl+C එබුවම summary එකක් දෙනවා. Connection එක නැති වුණාම ප්‍රශ්නය network එකේද, router එකේද, ISP එකේද කියලා කියනවා; desktop notification එකකුත් ඕනේ නම් `--notify` දාන්න. `ping` වගේම `-i` සහ `-W` ගන්නේ තත්පර වලින්. Windows `--probe` mode එක ගන්නේ milliseconds වලින්.

**Background එකේ:** `./install.sh --service` දැම්මාම හැම login එකකදීම PulsePing start වෙලා quiet mode එකේ තත්පර 5 කට සැරයක් Cloudflare ට ping කරනවා. Quiet mode එකේ log කරන්නේ drops, recoveries සහ විනාඩි 15 කට සැරයක් summary එකක් විතරයි: `journalctl --user -u pulseping -f` එකෙන් බලන්න. Target එක හරි interval එක හරි වෙනස් කරන්න `systemctl --user edit pulseping` run කරන්න.

**Linux වල Wi-Fi power saving:** `sudo iw dev wlan0 set power_save off` එකෙන් ඊළඟ reboot එක දක්වා off වෙනවා. NetworkManager තියෙනවා නම්, `/etc/NetworkManager/conf.d/wifi-powersave-off.conf` එකේ `[connection]` සහ `wifi.powersave = 2` දාලා NetworkManager restart කරන්න, එතකොට හැම වෙලේම off.

**අයින් කරන්න:** `./install.sh --uninstall`.

## නිර්දේශිත settings

බොහෝ දෙනාට හරියන්නේ Router probe on කරලා, Google DNS හෝ Cloudflare ට තත්පර 5 කට සැරයක් ICMP Ping. ඔබේ තත්ත්වයට අනුව වෙනස් කරන්න:

| තත්ත්වය | Target | Mode | Interval | සටහන් |
| --- | --- | --- | --- | --- |
| Phone hotspot (Hutch, Dialog, Mobitel, Airtel) | Google 8.8.8.8 හෝ Cloudflare 1.1.1.1 | ICMP; ICMP fail නම් TCP | 5 s | ප්‍රශ්නය phone link එකේද carrier එකේද කියලා බලන්න Router probe on කරලා තියන්න. PC එක hotspot එකට Wi-Fi වලින් connect නම් Wi-Fi power saving off කරන්න |
| USB 4G/5G dongle හෝ home router | Google හෝ Cloudflare | ICMP | 5 s | PC එකේ Wi-Fi එකත් තියෙනවා නම් **Adapter** එකෙන් dongle එක තෝරන්න |
| Online gaming | **Regions** එකෙන් ළඟම region එක, හෝ game server IP එක Custom URL එකක් විදිහට | ICMP හෝ TCP | 1 s | Game එක උඩින් Mini View පාවිච්චි කරන්න |
| Video calls / work from home | Google හෝ Cloudflare | ICMP | 2–5 s | Jitter බලන්න: 10 ms ට අඩු නම් smooth |
| VPN පාවිච්චි කරද්දි | Google හෝ Cloudflare | HTTP HEAD | 5 s | Tunnel එක හරහා test කරන්න **Adapter** එකෙන් VPN adapter එක තෝරන්න |
| අඩුම data ප්‍රමාණය | Cloudflare 1.1.1.1 | ICMP | 10 s | පැයකට 0.05 MB පමණ |
| ඔබේ carrier එක check කරන්න | Sri Lanka කාණ්ඩයෙන් ඔබේ carrier | HTTP හෝ TCP | 5 s | Carrier websites response එක slow වෙන්න පුළුවන්; network එකට දොස් කියන්න කලින් Google එක්ක සසඳන්න |
| Mac | Google හෝ Cloudflare | ICMP | 5 s | Notify on drops සහ Start at login on කරන්න; menu bar icon එකෙන් තත්ත්වය එක බැල්මෙන් පේනවා |
| Linux PC හෝ Raspberry Pi | `cloudflare` | `-m icmp` | `-i 5` | `./install.sh --service` දැම්මොත් හැම login එකකදීම run වෙනවා |

## ප්‍රශ්න සහ පිළිතුරු

PulsePing launch කළාට පස්සේ users අහපු ප්‍රශ්න, කෙලින්ම පිළිතුරු එක්ක.

### Online games වලින් ban වෙයිද? Anti-cheat එක්ක ආරක්ෂිතද?

ඔව්, ආරක්ෂිතයි. PulsePing කිසිම game එකක් open කරන්නේ, කියවන්නේ, inject කරන්නේ නැහැ. Windows network settings වෙනස් කරන්නෙත් නැහැ. Command prompt එකේ `ping` run කරනවා වගේ තමන්ගේම පොඩි probes විතරයි යවන්නේ. Anti-cheat systems (Vanguard, Easy Anti-Cheat, BattlEye) වලට මේක flag කරන්න හේතුවක් නැහැ.

### PulsePing කියන්නේ VPN එකක්ද, speed booster එකක්ද?

දෙකම නෙවෙයි. IP එක හංගන්නේ නැහැ, block කරපු sites open කරන්නේ නැහැ, free data දෙන්නේ නැහැ, package එකට වඩා download speed වැඩි කරන්නෙත් නැහැ. ඔබේ traffic එක යන්නේ කලින් ගිය පාරෙන්ම. කරන්නේ connection එක තත්පර කිහිපයක් idle වුණාට පස්සේ එන wake-up delay එකයි lag spikes ටිකයි නැති කරන එක. සාමාන්‍ය `ping -t 1.1.1.1` එකකිනුත් link එක wake කරලා තියාගන්න පුළුවන්. PulsePing ඒකට tray icon එක, login වෙද්දි auto start, stats, graph, alerts සහ router vs ISP check එක එකතු කරනවා.

### මගේ game ping එක අඩු කරයිද?

නැහැ. Game server එකට තියෙන දුර කිසිම app එකකට අඩු කරන්න බැහැ. PulsePing කරන්නේ packets අතරේ Wi-Fi හෝ mobile radio එක නිදාගන්න එක නිසා එන අමතර lag එක නවත්වන එක. Ping එක හැම වෙලේම වැඩි නම් හේතුව දුර හෝ ISP route එක. අහඹු විදිහට පනිනවා නම් PulsePing ගොඩක් වෙලාවට උදව් වෙනවා, ඒ වගේම ඒ පැනීම් එන්නේ කොහෙන්ද කියලා පෙන්වනවා.

### VPN එක්ක වැඩ කරයිද? VPN එක lag කරයිද?

වැඩ කරනවා, හැබැයි කැපී පෙනෙන load එකක් එකතු කරන්නේ නැහැ: තත්පර කිහිපයකට 1 KB ට අඩු probe එකයි. VPN on නම් probes tunnel එක හරහා යනවා, ඒ නිසා VPN එකේ ඇත්ත latency පේනවා. VPN link එකම wake කරලා තියාගන්න **Adapter** එකෙන් VPN adapter එක තෝරලා HTTP HEAD හෝ TCP mode දාන්න, මොකද සමහර VPNs ICMP drop කරනවා.

### Data කොච්චර යනවද?

ගොඩක් අඩුයි. Default තත්පර 5 interval එකට:

| Mode | පැයකට | පැය 24 කට |
| --- | --- | --- |
| ICMP Ping | 0.1 MB පමණ | 2 MB පමණ |
| TCP Connect | 0.25 MB පමණ | 6 MB පමණ |
| HTTP HEAD | 0.7–1.4 MB පමණ | 17–34 MB පමණ |

තත්පර 1 interval එකකට මේ වගේ පස් ගුණයක් පමණ යනවා. Router monitoring ඔබේ local network එක ඇතුළේ විතරයි, mobile data යන්නේ නැහැ.

### මගේ data package එකෙන් කැපෙයිද? Night හෝ YouTube packages ගැන?

PulsePing probes සාමාන්‍ය internet traffic විදිහට ගණන් වෙනවා. ඒ නිසා කැපෙන්නේ ඔබේ main (anytime) data වලින්, YouTube, social-media හෝ night-only package එකකින් නෙවෙයි. YouTube target එක තේරුවා කියලා YouTube data විදිහට ගණන් වෙන්නේ නැහැ. Main data ඉවර වුණොත් PulsePing නවත්වන්න, මොකද carrier එක out-of-bundle ගාස්තු අය කරන්න හෝ traffic block කරන්න පුළුවන්.

### Custom URL එක මොකටද? Game server එකක address එක හොයාගන්නේ කොහොමද?

Custom URL එකෙන් ඕනෑම server එකක් probe කරන්න පුළුවන්: ඔබේම website එක, work server එකක්, හෝ ඔබ ගහන game server එක. Game server IP එක හොයාගන්න game එකේ network stats overlay එක බලන්න, නැත්නම් game ගහද්දි **Resource Monitor** → Network → TCP Connections open කරලා game එක පාවිච්චි කරන remote address එක බලන්න. ගොඩක් games UDP පාවිච්චි කරනවා, PulsePing ට ඒක කෙලින්ම probe කරන්න බැහැ. එහෙම නම් ඒ IP එකටම ICMP එකෙන් ping කරන්න, නැත්නම් **Regions** එකෙන් ළඟම region එක පාවිච්චි කරන්න.

### Phone hotspot එකකට හොඳම mode එක මොකක්ද?

Router probe on කරලා, 8.8.8.8 හෝ 1.1.1.1 ට තත්පර 5 කට සැරයක් ICMP Ping. ICMP එකේ failures විතරක් පෙන්වනවා නම් TCP Connect එකට මාරු වෙන්න. HTTP mode එකත් වැඩ කරනවා, හැබැයි data වැඩියෙන් යනවා. ඒ වගේම carrier websites (Hutch එකේ වගේ) response එක slow වෙන්න පුළුවන්, connection එක හරි වුණත් ඒක lag එකක් වගේ පේනවා.

### Valorant අගයන් නිවැරදිද?

ඒවා ඇස්තමේන්තු. Riot ගේම servers ping වලට පිළිතුරු දෙන්නේ නැති නිසා PulsePing probe කරන්නේ Riot game servers තියෙන ප්‍රදේශවලම තියෙන Amazon (AWS) servers. ඇත්ත in-game ping එක ළඟින්ම තියෙයි, හැබැයි හරියටම සමාන නැහැ. ඒ නිසා තමයි ඒ targets "(est.)" කියලා label කරලා තියෙන්නේ.

### Mac, Linux, phone හෝ smart TV එකක වැඩ කරයිද?

Mac සහ Linux වල ඔව්: [Mac වල PulsePing](#mac-වල-pulseping) සහ [Linux වල PulsePing](#linux-වල-pulseping) බලන්න. Phone හෝ smart TV version එකක් නැහැ. Android සඳහා, මේකට ආදර්ශය වුණු Z Pinger: Network Stabilizer Play Store එකේ තියෙනවා. Smart TVs (උදා: Samsung live-TV apps) වල මේක run කරන්න බැහැ. ඒ වගේම එකම Wi-Fi එකේ PC එකක PulsePing run කළා කියලා TV එකේ connection එක wake වෙන්නේ නැහැ.

### Admin rights ඉල්ලන්නේ ඇයි?

ඉල්ලන්නේ **Turn off** සහ **Restore Wi-Fi power saving** විතරයි, මොකද ඒවා වෙනස් කරන Device Manager setting එක Windows ආරක්ෂා කරනවා. ඒ දෙකෙන් එකක් ක්ලික් කරන හැම සැරේම Windows UAC prompt එකක් පෙන්වනවා. Probing, stats සහ අනිත් හැම දෙයක්ම admin rights නැතුවම ඔබ විදිහටම run වෙනවා. Mac සහ Linux versions කවදාවත් admin rights ඉල්ලන්නේ නැහැ.

### මොනවද යවන්නේ, මොනවද save කරන්නේ?

යවන්නේ ඔබ තේරූ target එකටයි ඔබේ router එකටයි probes විතරයි. Account එකක් නැහැ, analytics නැහැ, රහසින් දත්ත යවන්නේ නැහැ. Settings save කරන්නේ `%APPDATA%\PulsePing\settings.ini` එකේ, errors `%APPDATA%\PulsePing\error.log` එකේ. වෙන කිසිම දෙයක් ඔබේ PC එකෙන් එළියට යන්නේ නැහැ.

### ආරක්ෂිතද? Check කරලා තියෙනවද?

සම්පූර්ණ source code එක GitHub එකේ public. හැම release එකක්ම ඒ code එකෙන්ම GitHub Actions මගින් automatically build වෙනවා, ඒ වගේම හැම release එකකම verify කරන්න පුළුවන් SHA-256 checksum එකක් තියෙනවා. v1.3.0 ට කලින් කරපු සම්පූර්ණ code සහ security review එකකදී හානිකර හැසිරීමක් හමු වුණේ නැහැ: හංගපු network calls නැහැ, තමන්ගේ settings folder එකෙන් පිට files access කරන්නේ නැහැ. v1.4.0 එකේ ආපු Wi-Fi power saving switch එකත් ඒ විදිහටම review කළා: ඒකේ admin කොටසට වෙනස් කරන්න පුළුවන් ඇත්තටම install කරලා තියෙන Wi-Fi adapters වල power setting එක විතරයි.

### Windows SmartScreen warning එකක් පෙන්වන්නේ ඇයි?

App එක තවම code-sign කරලා නැහැ, මොකද නොමිලේ දෙන project එකකට signing certificates ගොඩක් මිල අධිකයි. අලුත්, sign නොකරපු ඕනෑම app එකකට Windows warning එකක් දෙනවා. Checksum එක verify කරලා **More info** → **Run anyway** ක්ලික් කරන්න.

### Office හෝ campus Wi-Fi එකට sign-in වෙන්න ඕනේ. වැඩ කරයිද?

Captive portal එකකට හෝ proxy එකකට sign-in ඕනේ නම් browser එකෙන් sign in වෙනකම් HTTP mode එකේ failures (407, 502 හෝ 504) පෙන්වනවා. ඒක ප්‍රයෝජනවත්: connection එක ඇත්තටම online නැති බව ඒකෙන් කියනවා.

### Project එකට මොකද වුණේ? තවම maintain කරනවද?

ඔව්. PulsePing පළමු release එකේ ඉඳන් සති කිහිපයකින් v1.5.0 දක්වා ආවා, community එකේ දායකත්වයෙන්: TCP mode, command line, light theme, adapter picker, UI polish, Wi-Fi power saving switch එක, website එක සහ සිංහල/දෙමළ translations හැම එකක්ම contributors ලාගෙන්. v1.4.0 එකෙන් Linux version එක ආවා, v1.5.0 එකෙන් Mac app එකයි Mac command එකයි ආවා, දෙකම contributor කෙනෙක් හදපු. අලුත් updates Releases page එකේ පළ වෙනවා.

## වඩා stable connection එකකට උපදෙස්

ප්‍රශ්නය තියෙන්නේ කොහෙද කියලා PulsePing කියනවා; මේ වෙනස්කම් ගොඩක් වෙලාවට ඒක හදනවා.

- **මුලින්ම router line එක බලන්න.** Router එකේම spikes තියෙනවා නම් ප්‍රශ්නය ගෙදර ඇතුළේ: දුර්වල Wi-Fi, කාර්යබහුල channel එකක්, නැත්නම් PC එකෙන් ඈත තියෙන phone hotspot එකක්. ISP එකට දොස් කියන්න කලින් ඒක හදන්න.
- **ළඟට යන්න හෝ cable එකක් පාවිච්චි කරන්න.** Phone hotspot එකක් නම් phone එක PC එකට ළඟින්, charge වෙන්න තියන්න. Battery එක අඩු වුණාම හෝ රත් වුණාම phones hotspot එක throttle කරනවා. USB tether කරපු hotspot එකක් සාමාන්‍යයෙන් Wi-Fi එකට වඩා stable.
- **5 GHz Wi-Fi පාවිච්චි කරන්න**, router එකේ තියෙනවා නම්. 2.4 GHz එකට වඩා interference අඩුයි, හැබැයි range එක අඩුයි.
- **Wi-Fi power saving off කරන්න.** **Adapter** → **Turn off Wi-Fi power saving** ක්ලික් කරලා Windows prompt එකට Yes දෙන්න. Game ගහද්දි Windows power plan එක Best performance කරන්න.
- **ලොකු downloads නවත්වන්න.** Steam updates, cloud backups සහ Windows Update slow links වල spikes ඇති කරනවා. හදිසියේ spikes එන්න පටන් ගත්තොත් වෙන මොනවද download වෙන්නේ කියලා බලන්න.
- **Carrier එකකට දොස් කියන්න කලින් targets සසඳන්න.** Google smooth, carrier website එක slow නම් slow වෙලා තියෙන්නේ website එක, ඔබේ connection එක නෙවෙයි.
- **පැමිණිලි කරද්දි CSV එකක් export කරන්න.** වෙලාවල් එක්ක loss සහ spikes පෙන්වන log එකක් ISP එකට කතා කරද්දි ශක්තිමත් සාක්ෂියක්.
- **Interval එක සාධාරණව තියන්න.** Power saving නවත්වන්න තත්පර 5 ඇති. තත්පර 0.5–1 වටින්නේ game ගහද්දි හෝ ප්‍රශ්නයක් හොයද්දි විතරයි.

## ගැටලු විසඳීම

| ගැටලුව | බොහෝ විට හේතුව | විසඳුම |
| --- | --- | --- |
| හැම ICMP probe එකක්ම fail | Network එක හෝ firewall එක ping block කරනවා | TCP Connect හෝ HTTP HEAD එකට මාරු වෙන්න |
| හැම mode එකකම හැම probe එකක්ම fail | Internet නැහැ, වැරදි adapter එකක්, හෝ sign-in page එකක් | **Adapter** එක Automatic කරලා, browser එකක් open කරලා portal එකකට sign in වෙන්න |
| HTTP එකේ 407, 502 හෝ 504 | Proxy එකක් හෝ captive portal එකක් | Browser එකෙන් sign in වෙන්න, හෝ ICMP පාවිච්චි කරන්න |
| Carrier target එකේ විතරක් latency වැඩියි | ඒ website එක slow විදිහට respond කරනවා | Google හෝ Cloudflare එක්ක සසඳන්න |
| Router line එක පේන්නේ නැහැ | Router probe off, හෝ gateway එකක් හමු වුණේ නැහැ (සමහර VPNs) | Router probe tick කරන්න; network එක මාරු වෙද්දි router එක ආයේ හොයාගන්නවා |
| App එක light mode එකෙන් open වුණා | Windows light mode එකේ, Theme එක System | **Theme** → **Dark** |
| Start with Windows වැඩ කරන්නේ නැහැ | `.exe` එක වෙන තැනකට ගෙනිච්චා | අලුත් තැනින් PulsePing එක සැරයක් open කරන්න; entry එක තනියම හදාගන්නවා |
| තේරූ adapter එක නැති වුණා | Unplug කළා හෝ disable කළා | PulsePing Automatic එකට මාරු වෙනවා; ආයේ ආවම තෝරන්න |
| PC එක wake කළාට පස්සේ මොහොතකට probes fail | Network එක reconnect වෙනවා | සාමාන්‍යයි: wake වෙලා මුල් තත්පර 30 ඇතුළත failures ගණන් ගන්නේ නැහැ |
| Menu එකේ තවම *Wi-Fi power saving: on (adapter)* කියනවා | Windows prompt එකට No කිව්වා | ආයේ ක්ලික් කරලා Yes තෝරන්න; power plan කොටස දැනටමත් කරලා ඉවරයි |
| භාෂාව තේරුවට පස්සෙත් window එක English | භාෂාව යෙදෙන්නේ restart කළාට පස්සේ | Tray එකෙන් PulsePing close කරලා (Exit) ආයේ open කරන්න |
| Linux: `pulseping: command not found` | `~/.local/bin` තවම PATH එකේ නැහැ | Logout වෙලා ආයේ login වෙන්න, නැත්නම් `~/.profile` එකට `export PATH="$HOME/.local/bin:$PATH"` දාන්න |
| Linux: හැම ICMP probe එකක්ම fail | ICMP block කරලා, නැත්නම් ඔබේ user ට ping කරන්න අවසර නැහැ | `-m tcp` හෝ `-m http` පාවිච්චි කරන්න |
| Mac: "PulsePing can't be opened" හෝ "Apple could not verify…" | App එක තවම notarize කරලා නැහැ | [Mac එකේ පළමු වතාවට open කිරීම](#mac-එකේ-පළමු-වතාවට-open-කිරීම) බලන්න |
| Mac: notifications එන්නේ නැහැ | macOS එක තවම අවසර දීලා නැහැ | System Settings → Notifications → **Script Editor** (PulsePing alerts පේන්නේ ඒක යටතේ) → notifications allow කරන්න |
| Mac: router line එක පේන්නේ නැහැ | Router එක ping වලට පිළිතුරු දෙන්නේ නැහැ, හෝ default route එකක් නැහැ | සමහර networks වල සාමාන්‍යයි; target stats තවම වැඩ කරනවා |
| App එක crash වුණා හෝ අමුතු විදිහට හැසිරුණා | Bug එකක් | GitHub issue එකක් එක්ක `%APPDATA%\PulsePing\error.log` යවන්න |

## උදව්, දායක වීම සහ ස්තුතිය

PulsePing MIT license එක යටතේ community එකෙන් හදන project එකක්; bug reports, අදහස් සහ pull requests සාදරයෙන් පිළිගන්නවා.

- **Bug එකක් report කරන්න හෝ feature එකක් ඉල්ලන්න:** [GitHub](https://github.com/Chathuranga97lj/pulseping/issues) එකේ issue එකක් open කරන්න. `error.log` එක attach කරලා, පාවිච්චි කරපු mode එකයි target එකයි කියන්න.
- **Security ගැටලුවක් report කරන්න:** Public issue එකක් open නොකර repository එකේ `SECURITY.md` එක අනුගමනය කරන්න.
- **Code එකට දායක වෙන්න:** `CONTRIBUTING.md` කියවන්න. App එක `build.bat` එකෙන් Windows එකේම C# compiler එකෙන් build වෙනවා, `test.bat` එකෙන් tests run වෙනවා.
- **Website:** [chathuranga97lj.github.io/pulseping](https://chathuranga97lj.github.io/pulseping/)
- **Download:** [Releases](https://github.com/Chathuranga97lj/pulseping/releases). සම්පූර්ණ වෙනස්කම් ඉතිහාසය: `CHANGELOG.md`.

**ස්තුතිය**

- [Z Pinger: Network Stabilizer](https://play.google.com/store/apps/details?id=com.zentix.zpinger) (ZentixTeam) — මේ project එක පටන් ගන්න අදහස දුන්නු Android app එක. ඔවුන්ට අපගේ හෘදයාංගම ස්තුතිය.
- Pulitha Mohotti ([i12hacku](https://github.com/i12hacku)): TCP mode, command line, light theme, adapter picker, UI polish, Wi-Fi power saving switch එක, website එක සහ bug fixes.
- Umesh Tharuka ([umeshtharukaofficial](https://github.com/umeshtharukaofficial)): සිංහල සහ දෙමළ translations සහ Language menu එක.
- Chiran Pathirana ([chiranpathirana](https://github.com/chiranpathirana)): Mac වල PulsePing (app එකයි macOS command එකයි), notifications සහ loss-cause messages.
- Kaveesha Nirooshan ([knirooshan](https://github.com/knirooshan)): router diagnosis වැඩිදියුණු කිරීම්, network-change handling සහ Valorant region estimates.
- නිර්මාණය සහ නඩත්තුව: Chathuranga ([Chathuranga97lj](https://github.com/Chathuranga97lj)).
