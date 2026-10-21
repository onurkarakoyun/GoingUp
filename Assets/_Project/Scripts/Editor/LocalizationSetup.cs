using System.Collections.Generic;
using Elevator.Core.Localization;
using UnityEditor;
using UnityEngine;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Seeds Resources/LocalizationTable. Build All adds missing keys and refreshes texts nobody
    /// edited; translations edited in the Inspector survive. "Reset To Defaults" rewrites all.
    /// </summary>
    internal static class LocalizationSetup
    {
        [MenuItem("Elevator/Localization/Reset Table To Defaults")]
        private static void ResetMenu()
        {
            Ensure(resetSeeded: true);
            Debug.Log("[Elevator] Localization table reset to defaults.");
        }

        internal static LocalizationTableSO Ensure(bool resetSeeded = false)
        {
            AudioSetup.EnsureFolderPath(AudioSetup.ResourcesDir);
            var table = GetOrCreate<LocalizationTableSO>(AudioSetup.ResourcesDir, LocalizationTableSO.ResourcePath);
            var index = new Dictionary<string, LocalizedEntry>();
            foreach (LocalizedEntry e in table.Entries) if (e != null && !string.IsNullOrEmpty(e.Key)) index[e.Key] = e;

            foreach ((string key, string tr, string en) in Defaults)
            {
                if (index.TryGetValue(key, out LocalizedEntry existing))
                {
                    // Untouched text follows new defaults; edited text is kept (unless reset).
                    bool trUnedited = string.IsNullOrEmpty(existing.DefaultTr) || existing.Tr == existing.DefaultTr;
                    bool enUnedited = string.IsNullOrEmpty(existing.DefaultEn) || existing.En == existing.DefaultEn;
                    if (resetSeeded || trUnedited) existing.Tr = tr;
                    if (resetSeeded || enUnedited) existing.En = en;
                    existing.DefaultTr = tr;
                    existing.DefaultEn = en;
                    continue;
                }
                var entry = new LocalizedEntry { Key = key, Tr = tr, En = en, DefaultTr = tr, DefaultEn = en };
                table.Entries.Add(entry);
                index[key] = entry;
            }
            table.InvalidateCache();
            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssets();
            return table;
        }

        private static readonly (string key, string tr, string en)[] Defaults =
        {
            // ---------------------------------------------------------- main menu
            ("ui.menu.play", "OYNA", "PLAY"),
            ("ui.menu.continue", "DEVAM", "CONTINUE"),
            ("ui.menu.archive", "REHBER", "ARCHIVE"),
            ("ui.menu.settings", "AYARLAR", "SETTINGS"),
            ("ui.menu.quit", "ÇIKIŞ", "QUIT"),
            ("ui.settings.title", "BAKIM PANOSU", "MAINTENANCE PANEL"),
            ("ui.settings.master", "ANA SES", "MASTER"),
            ("ui.settings.music", "MÜZİK", "MUSIC"),
            ("ui.settings.sfx", "EFEKT", "SFX"),
            ("ui.settings.language", "DİL", "LANGUAGE"),
            ("ui.common.back", "GERİ", "BACK"),

            // ---------------------------------------------------------- archive chrome
            ("ui.archive.title", "ASANSÖR SAHA KILAVUZU", "ELEVATOR FIELD MANUAL"),
            ("ui.archive.tab.skills", "YETENEKLER", "SKILLS"),
            ("ui.archive.tab.items", "EŞYALAR", "ITEMS"),
            ("ui.archive.tab.minigames", "MİNİ OYUNLAR", "MINI-GAMES"),
            ("ui.archive.tab.threats", "BOSSLAR VE DÜŞMANLAR", "THREATS & BOSSES"),
            ("ui.archive.empty", "Soldan bir kayıt seç.", "Select an entry on the left."),
            ("ui.archive.key", "TUŞ", "KEY"),
            ("ui.archive.slot", "YUVA", "SLOT"),
            ("ui.archive.cooldown", "BEKLEME", "COOLDOWN"),
            ("ui.archive.seconds", "sn", "s"),
            ("ui.archive.effects", "ETKİLER", "MODIFIERS"),
            ("ui.archive.trigger", "TETİKLENEN ETKİ", "TRIGGER EFFECT"),
            ("ui.archive.installs", "TAKILDIĞI YER", "INSTALLS INTO"),
            ("ui.archive.floor_button", "Asansör paneli, Kat {0} düğmesi", "Elevator panel, Floor {0} button"),
            ("ui.archive.howto", "NASIL ÇÖZÜLÜR", "HOW TO SOLVE"),
            ("ui.archive.reward", "ÖDÜL", "REWARD"),
            ("ui.archive.hp", "CAN", "HP"),
            ("ui.archive.speed", "HIZ", "SPEED"),
            ("ui.archive.contact", "TEMAS HASARI", "CONTACT DAMAGE"),
            ("ui.archive.attacks", "SALDIRI DÜZENİ", "ATTACK PATTERN"),
            ("ui.archive.tips", "TAKTİK", "TACTICS"),
            ("ui.archive.rating.low", "DÜŞÜK", "LOW"),
            ("ui.archive.rating.medium", "ORTA", "MEDIUM"),
            ("ui.archive.rating.high", "YÜKSEK", "HIGH"),
            ("ui.archive.rating.extreme", "AŞIRI", "EXTREME"),
            ("ui.archive.redacted", "[VERİ SİLİNDİ]", "[DATA EXPUNGED]"),
            ("ui.archive.badge.skill", "AKTİF YETENEK", "ACTIVE SKILL"),
            ("ui.archive.badge.passive", "PASİF EŞYA", "PASSIVE ITEM"),
            ("ui.archive.badge.repair", "TAMİR PARÇASI", "REPAIR PART"),
            ("ui.archive.badge.console", "SAHA KONSOLU", "FIELD CONSOLE"),
            ("ui.archive.badge.enemy", "DÜŞMAN", "ENEMY"),
            ("ui.archive.badge.miniboss", "MİNİ BOSS", "MINI-BOSS"),
            ("ui.archive.badge.finalboss", "SON BOSS", "FINAL BOSS"),
            ("ui.archive.slot.Mobility", "HAREKET", "MOBILITY"),
            ("ui.archive.slot.Control", "KONTROL", "CONTROL"),
            ("ui.archive.slot.Utility", "YARDIMCI", "UTILITY"),

            ("ui.archive.badge.weapon", "SİLAH", "WEAPON"),
            ("ui.archive.badge.floorboss", "KAT BOSSU", "FLOOR BOSS"),
            ("ui.archive.weapon.type", "TÜR", "TYPE"),
            ("ui.archive.weapon.melee", "Yakın dövüş", "Melee"),
            ("ui.archive.weapon.ranged", "Uzak", "Ranged"),
            ("ui.archive.weapon.combo", "KOMBO HASARI", "COMBO DAMAGE"),
            ("ui.archive.weapon.damage", "HASAR", "DAMAGE"),
            ("ui.archive.weapon.rate", "ATIŞ HIZI", "FIRE RATE"),
            ("ui.archive.weapon.parry", "MERMİ KESER", "CUTS BULLETS"),
            ("ui.archive.yes", "Evet", "Yes"),
            ("ui.archive.no", "Hayır", "No"),

            // ---------------------------------------------------------- floor
            ("room.start", "ASANSÖR", "ELEVATOR"),
            ("room.challenge", "MEYDAN OKUMA", "CHALLENGE"),
            ("room.miniboss", "MİNİ BOSS", "MINI-BOSS"),
            ("room.endboss", "USTABAŞI", "THE FOREMAN"),
            ("room.upgrade", "YÜKSELTME: BİRİNİ SEÇ", "UPGRADE: CHOOSE ONE"),
            ("room.weapon", "CEPHANELİK: SİLAHINI DEĞİŞTİR", "ARMORY: SWAP YOUR WEAPON"),
            ("room.hidden", "GİZLİ", "SECRET"),
            ("ui.escape.title", "ASANSÖRE YETİŞ!", "GET TO THE ELEVATOR!"),

            // ---------------------------------------------------------- weapons
            ("weapon.sword.name", "Kılıç", "Sword"),
            ("weapon.sword.desc", "Dengeli üçlü kombo: savuruş, ters savuruş, öne atılarak saplama. Yay içindeki mermileri keser.",
             "Balanced 3-hit combo: slash, back slash, lunging thrust. Cuts bullets inside its arc."),
            ("weapon.spear.name", "Mızrak", "Spear"),
            ("weapon.spear.desc", "Uzun menzilli, dar saplamalar. Son vuruşta ileri atılır. Düşmanı uzakta tutmak için ideal.",
             "Long, narrow thrusts; the last one lunges forward. Ideal for keeping enemies at a distance."),
            ("weapon.hammer.name", "Balyoz", "Sledgehammer"),
            ("weapon.hammer.desc", "Yavaş ama yıkıcı. Geniş savuruş ve ardından her yanı vuran bir çakma. Çok uzağa iter.",
             "Slow but devastating. A wide swing followed by a slam that hits all around. Huge knockback."),
            ("weapon.daggers.name", "İkiz Hançer", "Twin Daggers"),
            ("weapon.daggers.desc", "Çok hızlı dört vuruşluk kombo. Kısa menzil, düşük hasar; sürekli saldırırken hareket etmeye devam edebilirsin.",
             "A very fast 4-hit combo. Short reach, low damage; you keep moving while you attack."),
            ("weapon.crossbow.name", "Arbalet", "Crossbow"),
            ("weapon.crossbow.desc", "Basılı tutunca cıvata fırlatır. Uzaktan güvenli, ama mermi kesemez ve yakın dövüş yoktur.",
             "Hold to fire bolts. Safe at range, but it cannot cut bullets and has no melee."),

            // ---------------------------------------------------------- stats
            ("stat.MoveSpeed", "Hareket Hızı", "Move Speed"),
            ("stat.AttackDamage", "Hasar", "Damage"),
            ("stat.AttackRate", "Saldırı Hızı", "Attack Speed"),
            ("stat.DefenseInvulnerability", "Savunma", "Defense"),

            // ---------------------------------------------------------- skills
            ("skill.Skill_MirrorDash.name", "Ayna Atılışı", "Mirror Dash"),
            ("skill.Skill_MirrorDash.desc",
             "Hareket yönüne doğru hızla atılırsın. Geride kalan ayna sureti 2 saniye boyunca düşmanların dikkatini üstüne çeker. Kuşatıldığında çıkış yolu açmak için kullan.",
             "Dash in your move direction. A mirror decoy stays behind and draws enemy aggro for 2s. Use it to break out when you get surrounded."),
            ("skill.Skill_EMP.name", "EMP Patlaması", "EMP Blast"),
            ("skill.Skill_EMP.desc",
             "Etrafına elektromanyetik bir dalga yayar. 3 metre içindeki tüm düşmanlar 2,5 saniye sersemler. Konsol çözerken etrafını temizlemek için ideal.",
             "Releases an electromagnetic pulse. Every enemy within 3m is stunned for 2.5s. Ideal for buying time while you work a console."),
            ("skill.Skill_SteelCable.name", "Çelik Halat", "Steel Cable"),
            ("skill.Skill_SteelCable.desc",
             "Baktığın yöndeki ilk düşmana kanca fırlatır ve onu sana doğru çeker. Yol üstünde duvara çarparsa ek hasar alır.",
             "Hooks the first enemy in your facing direction and yanks it toward you. Slamming it into a wall on the way deals bonus damage."),

            // ---------------------------------------------------------- passive items
            ("item.magic_cloak.name", "Sihirli Pelerin", "Magic Cloak"),
            ("item.magic_cloak.desc",
             "Duman kadar hafif. Daha hızlı ve daha ölümcül olursun, ama darbe sonrası toparlanma süren biraz kısalır.",
             "Light as smoke. Faster and deadlier, but your recovery window after a hit is slightly shorter."),
            ("item.overcharged_battery.name", "Aşırı Yüklü Pil", "Overcharged Battery"),
            ("item.overcharged_battery.desc",
             "Kılıcın akımla vızıldar. Çok daha hızlı savurursun, ama her darbe biraz daha hafif vurur.",
             "Your blade hums with current. You swing much faster, but each strike hits slightly softer."),
            ("item.overcharged_battery.trigger",
             "Bir konsol çözüldüğünde odadaki düşmanlara yıldırım düşer. (Yakında)",
             "Solving a console strikes every enemy in the room with lightning. (Coming soon)"),
            ("item.broken_watch.name", "Kırık Saat", "Broken Watch"),
            ("item.broken_watch.desc",
             "Zaman etrafında duraksar. Darbe sonrası koruman uzar, ama adımların ağırlaşır.",
             "Time hesitates around you. Longer protection after a hit, but heavier steps."),
            ("item.broken_watch.trigger",
             "Canın azaldığında düşmanlar ve mermileri yavaşlar. (Yakında)",
             "At low health, enemies and their projectiles slow down. (Coming soon)"),

            ("item.rusty_gear.name", "Paslı Dişli", "Rusty Gear"),
            ("item.rusty_gear.desc", "Ağır ve tırtıklı. Daha sert vurursun, biraz yavaşlarsın.", "Heavy and jagged. Hits harder, moves a little slower."),
            ("item.oiled_boots.name", "Yağlı Botlar", "Oiled Boots"),
            ("item.oiled_boots.desc", "Gıcırdıyor ama hızlı.", "Squeaky, but fast."),
            ("item.fuse_box.name", "Sigorta Kutusu", "Fuse Box"),
            ("item.fuse_box.desc", "Kolların çalıntı akımla seğiriyor. Daha hızlı saldırırsın, darbe sonrası koruman kısalır.",
             "Your arms twitch with stolen current. Faster attacks, shorter protection after a hit."),
            ("item.thick_coat.name", "Kalın Palto", "Thick Coat"),
            ("item.thick_coat.desc", "Dolgulu iş kıyafeti. Darbe sonrası koruman uzar, biraz ağırlaşırsın.",
             "Padded workwear. Longer protection after a hit, a bit heavier."),

            // ---------------------------------------------------------- repair parts
            ("repair.repair_button_floor2.name", "Kat 2 Düğme Plakası", "Floor 2 Button Plate"),
            ("repair.repair_button_floor3.name", "Kat 3 Düğme Plakası", "Floor 3 Button Plate"),
            ("repair.repair_button_floor4.name", "Kat 4 Düğme Plakası", "Floor 4 Button Plate"),
            ("repair.repair_button_floor5.name", "Kırmızı Düğme", "The Red Button"),
            ("repair.desc",
             "Bir kat bossunu yendiğinde düşer. Asansöre geri dönüp paneldeki boş yuvaya takınca bir sonraki kat açılır.",
             "Dropped by a floor boss. Carry it back to the elevator and install it in the empty socket to unlock the next floor."),
            ("repair.repair_button_floor5.desc",
             "Panelin en tepesindeki mühürlü yuva. Şoför bu düğmeden bahsedilmesini sevmiyor.",
             "The sealed socket at the very top of the panel. The operator does not like it being mentioned."),

            // ---------------------------------------------------------- mini-games
            ("minigame.wire_match.name", "Kablo Eşleştirme", "Wire Matching"),
            ("minigame.wire_match.steps",
             "1. Soldaki renkli bir terminale tıkla; kablo imlecini takip eder.\n2. Aynı renkteki sokete tıkla.\n3. Dört kabloyu da bağla. Soketler her açılışta karışır.\nİpucu: Önce yakındaki düşmanları temizle, yanlış soket konsolu sarsar ve zaman kaybettirir.",
             "1. Click a colored terminal on the left; a live wire follows the cursor.\n2. Click the socket of the same color.\n3. Connect all four wires. Sockets are shuffled every activation.\nTip: clear nearby enemies first; a wrong socket rattles the console and costs time."),
            ("minigame.wire_match.reward", "Rastgele bir pasif eşya düşer. Oda kapıları açılır.", "Drops a random passive item. Unlocks the room doors."),
            ("minigame.pressure_valve.name", "Basınç Vanası", "Pressure Valve"),
            ("minigame.pressure_valve.steps",
             "1. İbre göstergede gidip gelir.\n2. İbre yeşil bölgedeyken vanaya tıkla.\n3. Dört temiz vuruş gerekir; her vuruşta bölge küçülür, ibre hızlanır.\nİpucu: Her ıska bir vuruşluk ilerlemeyi geri alır. Kaçarken değil, sakin bir anda tıkla.",
             "1. A needle sweeps the gauge.\n2. Click the valve while the needle is inside the green zone.\n3. Four clean hits solve it; each hit shrinks the zone and speeds up the needle.\nTip: every miss costs one hit of progress. Click in a calm moment, not mid-dodge."),
            ("minigame.pressure_valve.reward", "Rastgele bir pasif eşya düşer. Oda kapıları açılır.", "Drops a random passive item. Unlocks the room doors."),
            ("minigame.fuse_panel.name", "Sigorta Panosu", "Fuse Panel"),
            ("minigame.fuse_panel.steps",
             "Her yuvanın üstünde istediği amper yazar. Alttaki tepsiden bir sigortaya tıklayıp kaldır, sonra doğru yuvaya tıkla. Yanlış yuva kıvılcım çıkarır ve sigorta tepsiye geri düşer. Yerler her seferinde karışır.",
             "Every socket is labelled with the amperage it needs. Click a fuse in the tray to lift it, then click the matching socket. A wrong socket sparks and drops the fuse back. Positions are shuffled every time."),
            ("minigame.fuse_panel.reward", "Rastgele bir pasif eşya düşer. Oda kapıları açılır.", "Drops a random passive item. Unlocks the room doors."),
            ("minigame.pipe_flow.name", "Boru Hattı", "Pipe Flow"),
            ("minigame.pipe_flow.steps",
             "Su soldaki girişten akar. Borulara tıklayarak 90° çevir ve suyu sağda yanan çıkışa ulaştır. Bağlı borular maviye döner. Her seferinde yeni bir düzen çıkar.",
             "Water enters on the left. Click pipes to turn them 90° and lead the water to the lit outlet on the right. Connected pipes turn blue. A new layout every time."),
            ("minigame.pipe_flow.reward", "Rastgele bir pasif eşya düşer. Oda kapıları açılır.", "Drops a random passive item. Unlocks the room doors."),
            ("minigame.bullet_lock.name", "Mermi Kilidi", "Bullet Lock"),
            ("minigame.bullet_lock.steps",
             "Konsol açılınca odanın üst köşelerinde nişancılar belirir. Raydaki kilit sadece DÜŞMAN mermisiyle açılır: kilidin arkasına geç ki sana atılan mermiler kilide çarpsın. Kılıç ya da kendi atışların kilidi sadece sarsar. Üç isabet gerekir; ölen nişancılar kısa süre sonra geri gelir.",
             "Opening the console brings shooters to the top corners of the room. The lock on the rail only opens to ENEMY bullets: stand behind it so the shots aimed at you hit the lock. Your sword or your own shots only rattle it. Three hits are needed; killed shooters come back after a moment."),
            ("minigame.bullet_lock.reward", "Rastgele bir pasif eşya düşer. Oda kapıları açılır. Nişancılar kilitle birlikte ölür.", "Drops a random passive item. Unlocks the room doors. The shooters die with the lock."),

            // ---------------------------------------------------------- synergies / tags / scrap
            ("ui.synergies", "SİNERJİLER", "SYNERGIES"),
            ("ui.synergy_unlocked", "SİNERJİ", "SYNERGY"),
            ("tag.electric", "Elektrik", "Electric"),
            ("tag.metal", "Metal", "Metal"),
            ("tag.swift", "Çevik", "Swift"),
            ("tag.guard", "Koruma", "Guard"),
            ("synergy.short_circuit.name", "Kısa Devre", "Short Circuit"),
            ("synergy.short_circuit.desc", "Elektrik x2: saldırı hızı +%10; her 3. isabette en yakın düşmana bir kıvılcım sıçrar.",
             "Electric x2: +10% attack speed; every 3rd hit arcs a spark to the nearest enemy."),
            ("synergy.heavy_metal.name", "Ağır Metal", "Heavy Metal"),
            ("synergy.heavy_metal.desc", "Metal x2: hasar +%10; vuruşların düşmanları çok daha uzağa savurur.",
             "Metal x2: +10% damage; your hits knock enemies much further back."),
            ("synergy.tailwind.name", "Arka Rüzgar", "Tailwind"),
            ("synergy.tailwind.desc", "Çevik x2: hareket ve saldırı hızı +%10.", "Swift x2: +10% move and attack speed."),
            ("synergy.second_wind.name", "İkinci Nefes", "Second Wind"),
            ("synergy.second_wind.desc", "Koruma x2: savunma +%15; her 8 düşmanda 6 can yenilenir.",
             "Guard x2: +15% defense; every 8 kills restore 6 health."),
            ("upgrade.reinforced_hull.name", "Takviyeli Gövde", "Reinforced Hull"),
            ("upgrade.reinforced_hull.desc", "Her seviye: koşuya +10 maksimum canla başla.", "Each level: start runs with +10 max health."),
            ("upgrade.whetstone.name", "Bileği Taşı", "Whetstone"),
            ("upgrade.whetstone.desc", "Her seviye: +%8 hasar.", "Each level: +8% damage."),
            ("upgrade.greased_pulley.name", "Yağlı Makara", "Greased Pulley"),
            ("upgrade.greased_pulley.desc", "Her seviye: +%5 hareket hızı.", "Each level: +5% move speed."),
            ("upgrade.scrap_sense.name", "Hurda Sezgisi", "Scrap Sense"),
            ("upgrade.scrap_sense.desc", "Her seviye: toplanan hurda +%25.", "Each level: +25% scrap collected."),
            ("operator.opt.repair", "Kabini tamir et ({0} hurda)", "Repair the cabin ({0} scrap)"),
            ("operator.opt.ask", "Bir şey soracağım.", "I have a question."),
            ("operator.opt.back", "Boş ver.", "Never mind."),
            ("operator.repair.option", "{0}  {1}/{2}  -  {3} hurda", "{0}  {1}/{2}  -  {3} scrap"),
            ("operator.repair.maxed", "{0}  (tamam)", "{0}  (done)"),
            ("operator.repair.intro.1", "Hurda getirirsen bu kabini toparlarım. Elinde {0} parça var.",
             "Bring me scrap and I'll patch this cabin up. You've got {0} pieces."),
            ("operator.repair.intro.2", "Bu menteşeler kendi kendine düzelmiyor. {0} hurdayla ne yapabiliriz, bakalım.",
             "These hinges won't fix themselves. Let's see what {0} scrap buys."),
            ("operator.repair.bought.1", "Oldu. {0} hazır. {1}", "Done. {0} is in. {1}"),
            ("operator.repair.bought.2", "Biraz kaynak, biraz dua. {0} tamam. {1}", "A bit of welding, a bit of prayer. {0}, done. {1}"),
            ("operator.repair.bought.3", "{0}. Bir dahaki sefere daha çok getir. {1}", "{0}. Bring more next time. {1}"),
            ("operator.repair.poor.1", "Bunun için yeterli hurdan yok. Elinde {0} var.", "Not enough scrap for that. You have {0}."),
            ("operator.repair.poor.2", "Bedava tamir yok, evlat. {0} parça bunu karşılamaz.", "No free repairs, kid. {0} pieces won't cover it."),
            ("operator.askintro.1", "Sor bakalım.", "Go on, ask."),
            ("operator.askintro.2", "Merak ettiğin ne?", "What's on your mind?"),
            ("operator.tip.7", "Parlayan düşmanlar daha sert ama daha çok hurda düşürür. Hurda ölsen de seninle kalır.",
             "Glowing enemies hit harder but drop more scrap. Scrap stays with you even if you die."),
            ("operator.tip.8", "Aynı türden iki eşya yan yana gelince tuhaf şeyler olur. Eşyaların etiketlerine bak.",
             "Two items of the same kind do strange things together. Check the tags on what you pick up."),

            // ---------------------------------------------------------- pause / summary / HUD
            ("ui.pause.title", "DURAKLATILDI", "PAUSED"),
            ("ui.pause.resume", "DEVAM ET", "RESUME"),
            ("ui.pause.settings", "AYARLAR", "SETTINGS"),
            ("ui.pause.menu", "ANA MENÜ", "MAIN MENU"),
            ("ui.pause.back", "GERİ", "BACK"),
            ("ui.pause.master", "Ana Ses", "Master"),
            ("ui.pause.music", "Müzik / Ortam", "Music / Ambience"),
            ("ui.pause.sfx", "Efektler", "Effects"),
            ("ui.pause.language", "Dil", "Language"),
            ("ui.pause.hint", "Esc: devam  ·  Tab: harita", "Esc: resume  ·  Tab: map"),
            ("ui.summary.dead", "ÖLDÜN", "YOU DIED"),
            ("ui.summary.victory", "KAÇTIN", "ESCAPED"),
            ("ui.summary.floor", "Kat", "Floor"),
            ("ui.summary.time", "Süre", "Time"),
            ("ui.summary.kills", "Öldürülen", "Kills"),
            ("ui.summary.weapon", "Silah", "Weapon"),
            ("ui.summary.cause", "Ölüm sebebi", "Killed by"),
            ("ui.summary.cause.escape", "Asansör sensiz gitti", "The elevator left without you"),
            ("ui.summary.items", "TOPLANAN EŞYALAR", "ITEMS COLLECTED"),
            ("ui.summary.continue", "DEVAM", "CONTINUE"),
            ("ui.weapon.dps", "Hasar/sn", "DPS"),
            ("ui.weapon.speed", "Hız", "Speed"),
            ("ui.weapon.reach", "Menzil", "Reach"),
            ("ui.map.hint", "TAB", "TAB"),
            ("ui.timer", "SÜRE", "TIME"),

            // ---------------------------------------------------------- floors (names in dialogue)
            ("floor.1.name", "1. Kat", "Floor 1"),
            ("floor.2.name", "2. Kat", "Floor 2"),
            ("floor.3.name", "3. Kat", "Floor 3"),
            ("floor.4.name", "4. Kat", "Floor 4"),
            ("floor.5.name", "5. Kat: Asansör Odası", "Floor 5: The Elevator Chamber"),
            ("floor.-1.name", "-1. Kat: Atış Alanı", "Floor -1: Practice Range"),
            ("floor.-2.name", "-2. Kat: Eğitim", "Floor -2: Tutorial"),

            // ---------------------------------------------------------- elevator operator
            ("operator.name", "Şoför", "The Operator"),
            ("operator.first.1", "Hoş geldin, yolcu. Ben bu asansörün şoförüyüm.", "Welcome, passenger. I run this elevator."),
            ("operator.first.2", "Yukarıdaki katlar seni bekliyor, her biri bir öncekinden acımasız. Baştan söyleyeyim: kolay olmayacak.",
             "The floors above are waiting for you, each one crueler than the last. Let me say it now: it won't be easy."),
            ("operator.first.3", "Nereye gitmek istediğini bana söyle ya da paneldeki düğmelere bas. Hazır olduğunda bana tıkla.",
             "Tell me where you want to go, or press the buttons on the panel. Click me when you're ready."),
            ("operator.death.1", "Kolay olmayacağını söylemiştim. Kalk, tekrar dene.", "I told you it wouldn't be easy. Get up, try again."),
            ("operator.death.2", "Yine mi? Asansör seni geri getirdi. Her zaman getirir.", "Again? The elevator brought you back. It always does."),
            ("operator.death.3", "Ölmek burada bir son değil, sadece bir mola. Bir daha dene.", "Dying isn't an ending here, just a pause. Try once more."),
            ("operator.death.4", "Hatalarından öğreniyorsun... umarım. Tekrar dene.", "You're learning from your mistakes... I hope. Try again."),
            ("operator.death.5", "Saymayı bıraktım. Ama sen bırakma.", "I've stopped counting. Don't you stop trying."),
            ("operator.death.6", "Bu kaçıncı oldu? Neyse. Kol hazır, sen hazır mısın?", "How many is that now? Never mind. The lever is ready. Are you?"),
            ("operator.escape.1", "Kurtulmuşsun. Az kalsın kapıları kapatıyordum.", "You made it. I almost closed the doors."),
            ("operator.escape.2", "Getirdiğin parça yeni bir düğmeyi çalıştırır. Bir kat daha açıldı.", "The part you brought wakes another button. One more floor is open."),
            ("operator.return.1", "Erken döndün. Bir şey mi unuttun?", "Back early. Forget something?"),
            ("operator.return.2", "Merak etme, kimseye söylemem. Hazır olduğunda söyle.", "Don't worry, I won't tell anyone. Say when you're ready."),
            ("operator.ask.1", "Nereye, yolcu?", "Where to, passenger?"),
            ("operator.ask.2", "Hangi kata?", "Which floor?"),
            ("operator.ask.3", "Söyle bakalım, nereye?", "Go on, where to?"),
            ("operator.nofloor.1", "Şu an hiçbir düğme çalışmıyor. Önce bir parça bulman gerek.", "No button works right now. You'll need to find a part first."),
            ("operator.opt.floor", "{0}", "{0}"),
            ("operator.opt.where", "Burası neresi?", "Where are we?"),
            ("operator.opt.who", "Sen kimsin?", "Who are you?"),
            ("operator.opt.tip", "Bir tavsiyen var mı?", "Any advice?"),
            ("operator.opt.leave", "Şimdilik hiçbir yere.", "Nowhere for now."),
            ("operator.where.1", "Asansör. Her kat bir sınav, her düğme bir bedel.", "The elevator. Every floor is a trial, every button has a price."),
            ("operator.where.2", "Kırık düğmeleri onaracak parçaları katların sahipleri taşır. Onları al, yukarı çık.",
             "The parts that fix the broken buttons are carried by the masters of each floor. Take them, go up."),
            ("operator.who.1", "Şoför. Kolu ben çekerim.", "The operator. I pull the lever."),
            ("operator.who.2", "Kimin ineceğine ben karar vermem... henüz.", "I don't decide who gets off... yet."),
            ("operator.tip.1", "Çatlak bir duvar görürsen vur. Bazen arkasında güzel şeyler olur.", "If you see a cracked wall, hit it. Sometimes there's something nice behind it."),
            ("operator.tip.2", "İki mini boss ölmeden Ustabaşı'nın mührü açılmaz.", "The Foreman's seal won't open until both mini-bosses are dead."),
            ("operator.tip.3", "Parçayı alınca saat işlemeye başlar. İki dakika. Oyalanma.", "Once you take the part, the clock starts. Two minutes. Don't dawdle."),
            ("operator.tip.4", "Mermileri kılıçla kesebilirsin. Zamanlama her şeydir.", "You can cut bullets with a sword. Timing is everything."),
            ("operator.tip.5", "Tab'a basılı tut, katın haritasını görürsün.", "Hold Tab to see the floor's map."),
            ("operator.tip.6", "Kombonun son vuruşu en sert olanıdır. Onu boşa harcama.", "The last hit of a combo hits hardest. Don't waste it."),
            ("operator.go.1", "{0}. Sıkı tutun.", "{0}. Hold on tight."),
            ("operator.go.2", "{0}. Kapılar kapanıyor.", "{0}. Doors closing."),
            ("operator.tutorial.1", "Demek eğitimi bitirdin. Mankenler seni öldüremedi, bu iyiye işaret.",
             "So you finished training. The dummies couldn't kill you; that's a good sign."),
            ("operator.tutorial.2", "Gerçek katlar o kadar nazik değil. Hazır olduğunda 1. kata çıkarız.",
             "The real floors aren't that gentle. When you're ready, we go up to Floor 1."),

            // ---------------------------------------------------------- tutorial / practice signs
            ("tut.start", "Asansörün kapıları açık. WASD ile yürü ve sağdaki kapıdan çık.",
             "The elevator doors are open. Walk with WASD and leave through the door on the right."),
            ("tut.move", "SPACE: Ayna Atılması. Elektrikli zemin yanıp söner: kapalıyken geç ya da üstünden atıl.",
             "SPACE: Mirror Dash. The electric floor pulses: cross while it is off, or dash over it."),
            ("tut.attack", "SOL TIK (veya ok tuşları): saldır. Basmaya devam et: 3 vuruşluk kombo, son vuruş en sert. Mankenleri yık, kapı açılır.",
             "LEFT CLICK (or the arrow keys): attack. Keep pressing for a 3-hit combo; the last hit is the strongest. Break the dummies to open the door."),
            ("tut.parry", "Bu taret ateş eder. Kılıcını savurarak mermileri havada kes, sonra yaklaş ve yok et. Ölürsen burada yeniden doğarsın.",
             "This turret shoots. Swing your sword to cut bullets out of the air, then close in and destroy it. If you die, you come back here."),
            ("tut.console", "Konsola tıkla ve bulmacayı çöz; oda açılır. Düşmanlar gelirken hareket etmeye devam et. Çatlak duvarı gördün mü? Kılıçla 3 kez vur.",
             "Click the console and solve the puzzle to open the room. Keep moving while enemies come. See the cracked wall? Hit it 3 times."),
            ("tut.hidden", "Gizli oda! Eşyalar seni kalıcı olarak güçlendirir.", "A secret room! Items make you permanently stronger."),
            ("tut.skills", "Q: EMP yakındaki düşmanları sersemletir. E: Çelik Halat bir düşmanı sana çeker. Son dalgaları temizle.",
             "Q: EMP stuns nearby enemies. E: Steel Cable yanks an enemy to you. Clear the last waves."),
            ("tut.exit", "Eğitim bitti. Asansöre bin.   TAB: harita   ESC: menü", "Training complete. Step into the elevator.   TAB: map   ESC: menu"),
            ("tut.practice", "Bir silaha dokun, al ve dene; istediğin zaman değiştir. Mankenler asla karşılık vermez.",
             "Touch a weapon to take it; swap any time. The dummies never fight back."),
            ("room.practice", "ATIŞ ALANI  -1", "PRACTICE RANGE  -1"),
            ("operator.leave.1", "Ben buradayım. Her zaman buradayım.", "I'll be here. I'm always here."),
            ("minigame.memory_relay.name", "Hafıza Rölesi", "Memory Sequence"),
            ("minigame.memory_relay.steps",
             "1. Konsol 4 düğmesinde bir ışık dizisi yakar.\n2. Dizi bitince aynı sırayla düğmelere tıkla.\n3. Hata yaparsan yeni bir dizi oynatılır.\nİpucu: Dizi oynarken konsol kilitlidir; bu sürede kaçmaya ve ateş etmeye devam et.",
             "1. The console flashes a sequence on its 4 buttons.\n2. When it ends, click the buttons in the same order.\n3. A mistake replays a fresh sequence.\nTip: the console is locked while the sequence plays; keep moving and shooting meanwhile."),
            ("minigame.memory_relay.reward", "Rastgele bir pasif eşya düşer. Oda kapıları açılır.", "Drops a random passive item. Unlocks the room doors."),

            // ---------------------------------------------------------- threats
            ("threat.chaser.name", "Kovalayıcı", "Melee Chaser"),
            ("threat.chaser.attacks", "Doğrudan üstüne koşar ve temasla hasar verir. Gruplar halinde gelir.", "Runs straight at you and deals contact damage. Arrives in groups."),
            ("threat.chaser.tips", "Kombonun son vuruşu olan saplama, öndekini geri iter. Köşeye sıkışma; Ayna Atılışı ile sürüden sıyrıl.", "The combo's final thrust knocks the front one back. Don't get cornered; Mirror Dash out of the pack."),
            ("threat.shooter.name", "Ağlayan Maske", "Ranged Spitter"),
            ("threat.shooter.attacks", "Mesafesini korur ve sana doğru gözyaşı mermileri tükürür.", "Keeps its distance and spits tear projectiles at you."),
            ("threat.shooter.tips", "Kılıç savuruşu gözyaşlarını havada keser. Çelik Halat ile yakına çek ve hızlıca bitir.", "A sword swing cuts its tears out of the air. Yank it close with Steel Cable and finish it fast."),
            ("threat.charger.name", "Hücumcu Kalp", "Heart Charger"),
            ("threat.charger.attacks", "Kısa bir hazırlıktan sonra düz bir çizgide hızla saldırır. Duvara çarparsa sersemler.", "Winds up briefly, then charges in a straight line. Stuns itself if it hits a wall."),
            ("threat.charger.tips", "Hazırlık titremesini gördüğünde yana çekil. Duvara çarptıktan sonraki sersemlemeyi cezalandır.", "Step aside when you see the wind-up shake. Punish the stun after it hits a wall."),
            ("threat.turret.name", "Kafatası Tareti", "Skull Turret"),
            ("threat.turret.attacks", "Yerinden kıpırdamaz. Belirli aralıklarla 4 ya da 8 yöne sabit bir mermi deseni atar. Geri itilemez.", "Never moves. Fires a fixed 4- or 8-way pattern on a timer. Cannot be knocked back."),
            ("threat.turret.tips", "Mermi hatlarının arasından yaklaş; gelen mermiyi kılıçla kes, atışlar arasında kombonu bitir.", "Approach between its bullet lanes; cut incoming shots and finish your combo between volleys."),
            ("threat.miniboss_f1.name", "Ağlayan Gardiyan", "The Weeping Warden"),
            ("threat.miniboss_f1.attacks",
             "Kırmızı parlayarak hücum hazırlar, sonra odayı boydan boya geçer. Ardından yoğun mermi halkaları yayar. Canı yarıya inince öfkelenir: daha hızlı hücum eder, daha sık halka atar.",
             "Glows red to telegraph a charge, then crosses the room. Follows up with dense projectile rings. Enrages at half health: faster charges, denser rings."),
            ("threat.miniboss_f1.tips",
             "Hücumu duvara çarptır; sersemleme anı tam bir kombo için en güvenli pencere. Halkalardaki mermileri kılıçla keserek kendine yol aç. EMP onu kısa süreliğine sersemletir.",
             "Bait the charge into a wall; the stun is the safest window for a full combo. Cut a path through the rings with your sword. EMP stuns it briefly."),
            ("threat.miniboss_f1b.name", "Paslı Kalp", "The Rust Heart"),
            ("threat.miniboss_f1b.attacks",
             "Turuncu parlayıp çok hızlı hücum eder, duvara çarpınca uzun süre sersemler. Arada iki seyrek mermi halkası atar.",
             "Glows orange and charges very fast; stuns itself for a long time when it hits a wall. Fires two sparse rings in between."),
            ("threat.miniboss_f1b.tips",
             "Hücum çizgisinden yana çekil ve onu duvara gönder. Sersemlemişken tam kombo indir.",
             "Sidestep the charge line and send it into a wall. Land a full combo while it is stunned."),
            ("threat.miniboss_shatter.name", "Paramparça", "The Shatterling"),
            ("threat.miniboss_shatter.attacks",
             "Hiç ateş etmez; hep odanın en sağında ya da en solunda durur. Titreyip parlayınca küp küp çözülür: her küp kendi kavisinde karşı kenara uçar ve orada gövdeyi parça parça yeniden kurar. Uçan küpler değdiği yeri yakar. Canı yarıya inince daha az bekler, küpler daha hızlı ve daha geniş kavislerle uçar.",
             "Never shoots; it always clings to the far left or far right of the room. When it shakes and glows it comes apart cube by cube: each cube flies on its own arc to the opposite edge and rebuilds the body there piece by piece. Flying cubes hurt on touch. Below half health it rests less and its cubes fly faster on wider arcs."),
            ("threat.miniboss_shatter.tips",
             "Sadece bir arada dururken hasar alır: birleştiği anda yanına koş ve kombonu indir, titremeye başlayınca uzaklaş. Küp akışının arasındaki boşluklardan geç; gövdenin toplandığı kenara erken gitme.",
             "It only takes damage while assembled: rush it as soon as it reforms, back off when it starts shaking. Weave through the gaps in the stream of cubes, and don't stand where the body is rebuilding."),
            ("threat.endboss_f1.name", "Ustabaşı", "The Foreman"),
            ("threat.endboss_f1.attacks",
             "Kat 1'in sahibi. Sırayla döner mermi sarmalı, art arda üç hücum ve kovalayıcı çağırma yapar. Canı yarıya inince her şey hızlanır ve hücumlar mermi halkasıyla biter. İki mini boss ölmeden mührü açılmaz.",
             "Owner of Floor 1. Cycles a rotating bullet spiral, a chain of three charges and a chaser summon. At half health everything speeds up and charges end in a bullet ring. Its seal stays shut until both mini-bosses are dead."),
            ("threat.endboss_f1.tips",
             "Sarmalda boşluğu takip ederek etrafında dön. Çağrılan kovalayıcıları hemen temizle. Duvara çarptırdığın hücum zinciri bitirir. Düşürdüğü tamir parçasını alınca 2 dakikalık kaçış başlar.",
             "Circle it following the gap in the spiral. Clear summoned chasers quickly. A charge into a wall ends the chain. Taking the repair part it drops starts a 2-minute escape."),
            ("threat.final_operator.name", "Asansör ve Şoför", "The Elevator & Operator"),
            ("threat.final_operator.attacks", "Kat 5. Bilinen tek kayıt: \"Kol çekildiğinde herkes iner.\"", "Floor 5. The only surviving record: \"When the lever is pulled, everyone gets off.\""),
            ("threat.final_operator.tips", "Bu kayıt eksik. Kırmızı düğmeyi bulmadan yukarı çıkma.", "This record is incomplete. Do not go up without the red button."),
        };
    }
}
