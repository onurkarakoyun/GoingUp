using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Gives every object in the game's scenes a Turkish name, word by word
    /// ("Room_3_2/Wall_North" -> "Oda_3_2/Duvar_Kuzey"). Proper names (Bigshot, Blingo...) and
    /// lowercase data ids (guardians_blade...) stay as they are.
    /// Objects whose names the game code reads (enemies, "Shadow") are left alone.
    /// Running it twice changes nothing.
    /// </summary>
    internal static class SceneOrganizer
    {
        private static readonly Dictionary<string, string> Words = new Dictionary<string, string>
        {
            // ---- groups and systems
            {"Systems","Sistemler"},{"World","Dünya"},{"UI","Arayüz"},{"Rooms","Odalar"},{"Actors","Karakterler"},
            {"Cameras","Kameralar"},{"Cabin","Kabin"},{"Environment","Çevre"},{"Pickups","Toplanabilirler"},
            {"Story","Hikaye"},{"Dressing","Dekor"},{"Juice","Efektler"},{"VFX","Efekt"},{"Scene","Sahne"},
            {"EventSystem","OlaySistemi"},{"Global","Genel"},{"Light","Işık"},{"2D","2B"},{"Camera","Kamera"},
            {"CameraRig","KameraDüzeneği"},{"PostFx","SonEfekt"},{"Volume","Ses"},{"Ambience","Ortam"},
            {"Ambient","Ortam"},{"Motes","Toz"},{"Canvas","Tuval"},{"GameFlowController","OyunAkışıKontrolcüsü"},
            {"ScreenFader","EkranKarartıcı"},{"MainMenuController","AnaMenüKontrolcüsü"},
            {"ElevatorHubController","AsansörKontrolcüsü"},{"WorldPointerRaycaster","DünyaTıklamaAlgılayıcı"},
            {"Overlay","Katman"},{"Iris","İris"},{"Rim","Kenar"},{"Blackout","Karartma"},
            {"DamageNumberSpawner","HasarSayısıÜretici"},{"Spawner","Üretici"},{"EscapeSpawner","KaçışÜretici"},
            {"EscapeController","KaçışKontrolcüsü"},{"EscapeDust","KaçışTozu"},{"EscapeTimer","KaçışSayacı"},
            {"Cutscene","AraSahne"},{"CutscenePlayer","AraSahneOynatıcı"},{"Caption","Altyazı"},{"CaptionBar","AltyazıŞeridi"},
            {"SkipRing","AtlamaHalkası"},{"Speaker","Konuşmacı"},
            // ---- rooms and level pieces
            {"Room","Oda"},{"Wall","Duvar"},{"Floor","Zemin"},{"Door","Kapı"},{"Doors","Kapılar"},{"DoorHole","KapıBoşluğu"},
            {"Doorway","KapıAğzı"},{"DoorLeft","KapıSol"},{"DoorRight","KapıSağ"},{"DoorIcon","KapıSimgesi"},
            {"Leaf","Kanat"},{"Arch","Kemer"},{"Portal","Geçit"},{"PortalBackstop","GeçitArkalığı"},{"Arrival","Varış"},
            {"SpawnPoint","DoğmaNoktası"},{"Point","Nokta"},{"Area","Alan"},{"Zone","Bölge"},{"Trigger","Tetik"},
            {"North","Kuzey"},{"South","Güney"},{"East","Doğu"},{"West","Batı"},
            {"Left","Sol"},{"Right","Sağ"},{"Top","Üst"},{"Bottom","Alt"},{"L","Sol"},{"R","Sağ"},
            {"up","yukarı"},{"down","aşağı"},{"left","sol"},{"right","sağ"},
            {"Glow","Parıltı"},{"ClearRing","TemizlemeHalkası"},{"Crack","Çatlak"},{"Cracked","Çatlak"},
            {"Shade","Gölge"},{"Lamp","Lamba"},{"Lamps","Lambalar"},{"Pipe","Boru"},{"Pipes","Borular"},
            {"Rivet","Perçin"},{"Chain","Zincir"},{"Plinth","Kaide"},{"Pedestal","Kaide"},{"Rack","Raf"},
            {"WeaponRack","SilahRafı"},{"Crates","Kasalar"},{"Drum","Davul"},{"Banner","Afiş"},{"Board","Tahta"},
            {"Cushion","Minder"},{"Pillow","Yastık"},{"Shaft","Kuyu"},{"Interior","İçMekan"},{"Surface","Yüzey"},
            {"Start","Başlangıç"},{"StartTile","BaşlangıçKaresi"},{"Secret","Gizli"},{"Hidden","Gizli"},
            {"Normal","Normal"},{"MiniBoss","AraBoss"},{"EndBoss","SonBoss"},{"Upgrade","Geliştirme"},
            {"Challenge","MeydanOkuma"},{"ChallengeReward","MeydanOkumaÖdülü"},{"MiniBossReward","AraBossÖdülü"},
            {"Reward","Ödül"},{"Seal","Mühür"},{"EndBossSeal","SonBossMührü"},{"Waves","Dalgalar"},
            {"Elevator","Asansör"},{"ElevatorExit","AsansörÇıkışı"},{"ElevatorReturnDoor","AsansörDönüşKapısı"},
            {"ElevatorPanel","AsansörPaneli"},{"TutorialExit","EğitimÇıkışı"},{"Tutorial","Eğitim"},
            {"Dummies","Kuklalar"},{"Circus","Sirk"},{"Wanderers","Gezginler"},
            // ---- puzzles and consoles
            {"Console","Konsol"},{"ConsoleSlot","KonsolYuvası"},{"ConsoleMachine","KonsolMakinesi"},
            {"Terminal","Terminal"},{"Relay","Röle"},{"Socket","Soket"},{"Outlet","Çıkış"},{"Inlet","Giriş"},
            {"Fuse","Sigorta"},{"Fuses","Sigortalar"},{"Wires","Kablolar"},{"SparkingWires","KıvılcımlıKablolar"},
            {"Valve","Vana"},{"ValveWheel","VanaÇarkı"},{"Gauge","Gösterge"},{"Needle","İbre"},{"Memory","Hafıza"},
            {"StatusLight","DurumIşığı"},{"RepairPlate","TamirPlakası"},{"Pip","Işık"},
            {"Chessroom","SatrançOdası"},{"ChessPuzzle","SatrançBulmacası"},{"King","Şah"},{"Piece","Parça"},
            {"Cup","Bardak"},{"Cuproom","BardakOdası"},{"CupGame","BardakOyunu"},{"Bunny","Tavşan"},{"Hand","El"},
            {"Balls","Toplar"},{"Bedroom","YatakOdası"},{"BedroomPuzzle","YatakOdasıBulmacası"},
            {"Abandoned","TerkEdilmiş"},{"TornFlap","YırtıkKapak"},{"WakeStar","UyanmaYıldızı"},{"RobeBlock","CübbeBlok"},
            {"Block","Blok"},{"Present","Hediye"},{"Mask","Maske"},{"Gem","Mücevher"},{"Rock","Kaya"},
            // ---- player, combat, pickups
            {"Player","Oyuncu"},{"Conductor","Kondüktör"},{"Weapon","Silah"},{"WeaponPivot","SilahPivotu"},
            {"WeaponChoice","SilahSeçimi"},{"SlashTrail","Kesmeİzi"},{"ThrustTrail","Saplamaİzi"},{"Muzzle","Namlu"},
            {"Item","Eşya"},{"Items","Eşyalar"},{"ItemChoice","EşyaSeçimi"},{"ItemPickup","EşyaAlma"},
            {"ProgressionItem","İlerlemeEşyası"},{"SecretItem","GizliEşya"},{"Pickup","Toplanabilir"},
            {"Heal","İyileşme"},{"Heart","Kalp"},{"Fire","Ateş"},{"FaceStar","YüzYıldızı"},
            {"Body","Gövde"},{"Head","Baş"},{"Face","Yüz"},{"FaceA","YüzA"},{"FaceB","YüzB"},{"Outline","Kontur"},
            {"AiFrame","Kare"},{"Visual","Görsel"},{"Art","Görsel"},{"Shake","Sarsıntı"},{"Shine","Parlama"},
            {"Tall","Uzun"},{"Short","Kısa"},{"Holder","Tutucu"},{"Core","Çekirdek"},{"Base","Taban"},{"base","taban"},
            // ---- UI
            {"Menu","Menü"},{"MainMenu","AnaMenü"},{"Pause","Duraklatma"},{"PauseMenu","DuraklatmaMenüsü"},
            {"OptionsPanel","SeçeneklerPaneli"},{"Settings","Ayarlar"},{"SettingsPage","AyarlarSayfası"},
            {"Languages","Diller"},{"LanguagesPage","DillerSayfası"},{"Language","Dil"},{"Turkish","Türkçe"},
            {"English","İngilizce"},{"Controls","Kontroller"},{"ControlsPage","KontrollerSayfası"},{"Control","Kontrol"},
            {"Credits","EmeğiGeçenler"},{"CreditsPage","EmeğiGeçenlerSayfası"},{"Compendium","Rehber"},{"Guide","Rehber"},
            {"Archive","Arşiv"},{"Play","Oyna"},{"Quit","Çıkış"},{"Resume","Devam"},{"Continue","Devam"},
            {"Close","Kapat"},{"Back","Geri"},{"Reset","Sıfırla"},{"Panel","Panel"},{"Plate","Plaka"},
            {"Button","Buton"},{"Label","Yazı"},{"Labels","Yazılar"},{"Text","Metin"},{"Title","Başlık"},
            {"Subtitle","AltBaşlık"},{"Header","Başlık"},{"Headline","BaşlıkŞeridi"},{"TitleBand","BaşlıkŞeridi"},
            {"HeaderOrnament","BaşlıkSüsü"},{"Rule","Çizgi"},{"GoldRule","AltınÇizgi"},{"Band","Şerit"},
            {"Icon","Simge"},{"Background","Arkaplan"},{"Bg","Arkaplan"},{"Backdrop","Fon"},{"Border","Çerçeve"},
            {"Frame","Çerçeve"},{"Inner","İç"},{"Fill","Dolgu"},{"FillArea","DolguAlanı"},{"Handle","Tutamaç"},
            {"Slide","Kaydırma"},{"Scroll","Kaydırma"},{"Viewport","Görünüm"},{"Content","İçerik"},{"List","Liste"},
            {"Grid","Izgara"},{"Card","Kart"},{"Template","Şablon"},{"Tab","Sekme"},{"Sections","Bölümler"},
            {"Inspector","Ayrıntı"},{"Detail","Ayrıntı"},{"Details","Ayrıntılar"},{"Description","Açıklama"},
            {"Empty","Boş"},{"Hint","İpucu"},{"Prompt","Uyarı"},{"Interact","Etkileşim"},{"InteractPrompt","EtkileşimUyarısı"},
            {"Key","Tuş"},{"Bind","Atama"},{"Move","Hareket"},{"Action","Eylem"},{"Value","Değer"},{"Values","Değerler"},
            {"Master","Ana"},{"Main","Ana"},{"Music","Müzik"},{"Sfx","Efekt"},{"Track","Ray"},{"Notch","Çentik"},
            {"Dim","Karartma"},{"Badge","Rozet"},{"Chip","Çip"},{"Emblem","Amblem"},{"Stamp","Mühür"},
            {"ClearedStamp","TemizlendiMührü"},{"Word","Kelime"},{"Dots","Noktalar"},{"Cells","Hücreler"},
            {"Bars","Çubuklar"},{"BarBg","BarArkaplanı"},{"Portrait","Portre"},{"PortraitBg","PortreArkaplanı"},
            {"PortraitFrame","PortreÇerçevesi"},{"Name","İsim"},{"Toast","Bildirim"},{"Polish","Cila"},
            {"HUD","HUD"},{"HealthBar","CanBarı"},{"MaxHealth","MaksCan"},{"BossBar","BossBarı"},{"ItemBar","EşyaÇubuğu"},
            {"Inventory","Envanter"},{"FloorTimer","KatSayacı"},{"FloorTitle","KatBaşlığı"},{"FloorIndicator","KatGöstergesi"},
            {"FloorDisplay","KatEkranı"},{"Time","Süre"},{"Map","Harita"},{"Minimap","MiniHarita"},{"MapZoom","HaritaYakınlaştırma"},
            {"MapFrame","HaritaÇerçevesi"},{"MapBackdrop","HaritaFonu"},{"HurtVignette","HasarVinyeti"},
            {"AlarmOverlay","AlarmKatmanı"},{"BloodGlow","KanParıltısı"},{"Damage","Hasar"},
            {"Stats","İstatistik"},{"StatsText","İstatistikMetni"},{"Record","Rekor"},{"Kills","Öldürmeler"},
            {"Nemesis","BaşDüşman"},{"Summary","Özet"},{"Run","Koşu"},{"RunSummary","KoşuÖzeti"},{"RunName","KoşuAdı"},
            {"Progress","İlerleme"},{"ItemsTitle","EşyalarBaşlığı"},{"Dialogue","Diyalog"},{"DialogueBox","DiyalogKutusu"},
            {"Choices","Seçenekler"},{"ChoiceTemplate","SeçenekŞablonu"},{"CloseUp","YakınÇekim"},{"ImageA","GörselA"},
            {"ImageB","GörselB"},{"Sign","Tabela"},{"doors","kapılar"},{"objects","objeler"},
        };

        // Room objects are named after their kind and map cell: "Weapon_5_0" -> "SilahOdası_5_0".
        private static readonly Dictionary<string, string> RoomKinds = new Dictionary<string, string>
        {
            {"Normal","Oda"},{"Start","BaşlangıçOdası"},{"Weapon","SilahOdası"},{"Upgrade","EşyaOdası"},
            {"MiniBoss","AraBossOdası"},{"EndBoss","SonBossOdası"},{"Hidden","GizliOda"},
            {"Challenge","MeydanOkumaOdası"},{"Tutorial","EğitimOdası"},
        };
        private static readonly Regex RoomName = new Regex(@"^([A-Za-z]+)_(-?\d+)_(-?\d+)$");

        // Whole names that read better as a phrase than word by word.
        private static readonly Dictionary<string, string> Whole = new Dictionary<string, string>
        {
            {"Main Camera","Ana Kamera"},{"Player_Back","Oyuncu_Sırtı"},{"PostFx_Volume","SonEfekt_Hacmi"},
            {"Global Light 2D","Genel Işık 2B"},{"Scene_Ambience","Sahne_Ortam_Sesi"},{"Ambient_Motes","Ortam_Tozu"},
        };

        private static readonly Regex Split = new Regex(@"([_\s\-\(\)\./]+)");
        private static readonly Regex Camel = new Regex(@"(?<=[a-zçğıöşü])(?=[A-ZÇĞİÖŞÜ])|(?<=[A-Z])(?=[A-Z][a-z])");

        /// <summary>Turkish name for an English object name (unchanged if it is already Turkish or a proper name).</summary>
        internal static string Tr(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            string whole;
            if (Whole.TryGetValue(name, out whole)) return whole;
            Match room = RoomName.Match(name);
            if (room.Success && RoomKinds.TryGetValue(room.Groups[1].Value, out whole))
                return whole + "_" + room.Groups[2].Value + "_" + room.Groups[3].Value;
            var sb = new StringBuilder();
            foreach (string part in Split.Split(name))
            {
                if (part.Length == 0) continue;
                if (Split.IsMatch(part)) { sb.Append(part); continue; }
                sb.Append(Word(part));
            }
            return sb.ToString();
        }

        private static string Word(string w)
        {
            string t;
            if (Words.TryGetValue(w, out t)) return t;
            if (char.IsLower(w[0]) || char.IsDigit(w[0])) return w; // data ids, numbers
            // Unknown compound: translate only when every piece is known ("StatusLight" -> "DurumIşığı").
            string[] pieces = Camel.Split(w);
            if (pieces.Length < 2) return w;
            var sb = new StringBuilder();
            foreach (string p in pieces)
            {
                if (!Words.TryGetValue(p, out t)) return w;
                sb.Append(t);
            }
            return sb.ToString();
        }

        /// <summary>True if <paramref name="t"/> is called <paramref name="english"/> or its Turkish name.</summary>
        internal static bool Is(Object o, string english) => o != null && (o.name == english || o.name == Tr(english));

        internal static bool Starts(Object o, string english) =>
            o != null && (o.name.StartsWith(english) || o.name.StartsWith(Tr(english)));

        /// <summary>Transform.Find that also matches the Turkish names ("Headline/Title" or "BaşlıkŞeridi/Başlık").</summary>
        internal static Transform Find(Transform t, string path)
        {
            if (t == null) return null;
            Transform hit = t.Find(path);
            if (hit != null) return hit;
            var tr = new StringBuilder();
            foreach (string seg in path.Split('/')) { if (tr.Length > 0) tr.Append('/'); tr.Append(Tr(seg)); }
            return t.Find(tr.ToString());
        }

        /// <summary>Objects the game code finds by name: never renamed (nor anything inside them).</summary>
        private static bool Protected(Transform t)
        {
            if (t.name == "Shadow" || t.name.StartsWith("Enemy_")) return true;
            foreach (Component c in t.GetComponents<Component>())
            {
                if (c == null) continue;
                string ns = c.GetType().Namespace ?? "";
                if (ns.StartsWith("Elevator.Enemies")) return true;
            }
            return false;
        }

        // Names Unity itself gives (new scene, UI menu): left in English, as everyone expects them.
        private static readonly HashSet<string> UnityNames = new HashSet<string>
        {
            "Main Camera","Global Light 2D","Directional Light","EventSystem","Global Volume","Canvas",
            "Background","Fill Area","Fill","Handle Slide Area","Handle","Viewport","Content",
            "Scrollbar Horizontal","Scrollbar Vertical","Sliding Area","Checkmark","Placeholder",
            "Template","Text (TMP)","Text","Item","Item Background","Item Checkmark","Item Label","Arrow",
        };

        private static string Squash(string s) => s.Replace("_", "").Replace(" ", "").ToLowerInvariant();

        /// <summary>
        /// Unity's own names, and objects named after the script they carry (MainMenuController,
        /// EventSystem, Scene_Ambience...), stay English. Everything else we built gets a Turkish name.
        /// </summary>
        private static bool KeepEnglish(Transform t)
        {
            if (UnityNames.Contains(t.name)) return true;
            string n = Squash(t.name);
            foreach (Component c in t.GetComponents<Component>())
                if (c != null && !(c is Transform) && Squash(c.GetType().Name) == n) return true;
            return false;
        }

        private static int RenameTree(Transform t)
        {
            if (Protected(t)) return 0;
            int n = 0;
            string tr = KeepEnglish(t) ? t.name : Tr(t.name);
            if (tr != t.name) { t.name = tr; n++; }
            foreach (Transform c in t) n += RenameTree(c);
            return n;
        }

        internal static int Organize(Scene scene)
        {
            int n = 0;
            foreach (GameObject root in scene.GetRootGameObjects()) n += RenameTree(root.transform);
            if (n > 0) EditorSceneManager.MarkSceneDirty(scene);
            return n;
        }

        /// <summary>Opens each scene, renames, saves.</summary>
        internal static void OrganizeScenes(IEnumerable<string> paths)
        {
            foreach (string path in paths)
            {
                if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path)) continue;
                Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int n = Organize(s);
                EditorSceneManager.SaveScene(s);
                Debug.Log($"[Elevator] {System.IO.Path.GetFileNameWithoutExtension(path)}: {n} obje Türkçe adlandırıldı.");
            }
        }

        [MenuItem("Elevator/Setup/Sahneleri Türkçe Adlandır")]
        private static void OrganizeAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var paths = new List<string>();
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes) paths.Add(s.path);
            OrganizeScenes(paths);
        }
    }
}
