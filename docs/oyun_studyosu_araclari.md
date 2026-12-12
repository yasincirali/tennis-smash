# "Claude'u oyun stüdyosuna çeviren" araçlar: tenis için karar (2026-12-12)

yasin 2026-12-12 bir Instagram gönderisi paylaştı (yedi araç) ve "yarayacak veya potansiyel faydası olanları ekle ve oyunları
tarat, onların da raporlarıyla revize et" dedi. Ölçüt: Unity 6 3D mobil oyun, bulutta Unity Editor yok, Birdie reposu yalnız okunur.

| Araç | Karar | Neden |
|---|---|---|
| Claude Code Game Studios (Donchitos, MIT) | **Eklendi** | Birdie için seçilip uyarlanmış 11 rol `.claude/agents/`'a kopyalandı, çalışma kuralı tenise göre yazıldı (`KAYNAK.md`). Tarama turları bu rollerle yapılır (aşağıda). |
| Unity MCP | **yasin'in bilgisayarında** | Açık bir Unity Editor'a bağlanır; bulutta Editor yok. Paket (`com.gamelovers.mcp-unity`) CI derlemesine girmesin diye repoya eklenmedi; kurulum adımı `YAPMAN_GEREKENLER.md`'de. Kurulursa sahne/konsol/profiler okuması bulut turunun göremediğini görür (gerçek kare süresi, Metal). |
| Blender MCP | Gerek yok (şimdilik) | Karakter ve klipler bulutta `bpy` ile koddan üretiliyor (`tool/karakter/tenis.py`), tekrarlanabilir. MCP yasin'in Blender'ını canlı sürer; elle modellemeye dönülürse açılır. |
| ACE-Step 1.5 (MIT) | **Sonra** | Yerelde müzik üretir; bulutta GPU yok. Menü müziği işi gelince yasin'in GPU'lu makinesinde ya da acemusic.ai deneme sürümüyle; ticari kullanım MIT'le serbest görünüyor, eğitim verisi iddiası projenin kendi sözü. |
| Playwright | Karşılığı var | Tarayıcı oyunları için. Bizde aynı işi ekran turu yapıyor (`unity-ekran.yml`: Linux oyuncusu oyunu açar, oynar, kare ve rapor yazar). |
| pixelfx (244 efekt, MIT) | Uygun değil | Kodla çizilen piksel sanatı 2D efektler; oyunun 3D tarzına uymaz. Toz/iz efektleri `Game/CourtView.cs` ve `His.cs`'te. |
| Three.js Game Skills | Uygun değil | Tarayıcı 3D (Three.js); oyun Unity'de. |

## Tarama turu

Her tur en fazla üç rol, dar görevle, paralel: `game-designer` (vuruş dinamiği, tek el kontrol, tutarlılık), `technical-artist`
(klipler: gerçek tenis duruşu ve adımları), `performance-analyst` (Game/ kare başı ayırma, takılma riski). Raporlar
`/mnt/project-files/tennis-smash/tarama/tur-<n>/`; YAP / YAPMA / SONRA kararı ve uygulama çağıran thread'de.
