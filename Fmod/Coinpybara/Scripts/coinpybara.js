// Coinpybara — dựng dự án FMOD từ danh mục âm của Unity (AI tích hợp FMOD, 30/11/2026; Docs/HANDOFF_Coinpybara_FMOD.md).
//
// Danh mục: Scripts/coinpybara_catalog.json (cạnh file này) — Unity xuất bằng menu
//   Coinpybara ▸ Âm thanh ▸ FMOD: nối dự án + xuất danh mục.
// Menu trong FMOD Studio: Scripts ▸ Coinpybara ▸ Đồng bộ toàn bộ.  Sửa file này xong: Scripts ▸ Reload.
// Mỗi lần chạy ghi báo cáo vào ai_report.txt (thư mục dự án FMOD) — AI đọc để kiểm tra kết quả. Không commit.
//
// Đồng bộ (Đợt 1 — "nghe y như cũ"):
//   • bus Music, Ambience, SFX, UI, Voice (ra Master); VCA Music = Music + Ambience, VCA SFX = SFX + UI + Voice;
//   • bank Music, SFX, Voice_vi (Master có sẵn);
//   • mỗi âm một sự kiện 2D ở <thư mục>/<mã> (thư mục, bus, bank do Unity tính — Assets/Scripts/Audio/FmodRoute.cs);
//   • âm lượng sự kiện 0 dB: âm lượng, lệch cao độ, cooldown, số bản chồng vẫn do game áp lúc phát (theo SoundCatalog);
//   • nhạc phát thẳng từ đĩa (streaming); nhạc lặp liền mạch (endCrossfade = 0, vd mus_minigame) có vùng lặp trên
//     dòng thời gian; bài hoàn chỉnh (endCrossfade > 0) không lặp — game tự nối lại từ đầu.
// Sự kiện đã có thì GIỮ phần âm thanh bên trong (người chỉnh tay trong FMOD Studio không bị ghi đè), chỉ sửa chỗ đặt
// (thư mục, bus, bank) và âm lượng 0 dB. Sự kiện ở chỗ cũ event:/<mã> (Đợt 0) được dời vào đúng thư mục.

var coinpybara = (function () {
    var lines = [];

    function say(s) {
        lines.push(String(s));
        console.log(s);
    }

    /**
     * Thư mục dự án FMOD. Tài liệu ghi studio.project.filepath là thuộc tính, nhưng ở 2.03.15 đọc ra undefined (30/11/2026).
     * Thử cả thuộc tính lẫn hàm; không được thì dùng COINPYBARA_DIR do Unity ghi sẵn (Scripts/coinpybara_dir.js).
     */
    function projectDir() {
        var tries = [];
        var fp = studio.project.filepath;
        try { if (typeof fp === 'function') fp = fp.call(studio.project); } catch (e) { tries.push('filepath(): ' + e); }
        tries.push('filepath = ' + typeof fp + ' "' + fp + '"');
        var p = fp ? String(fp).replace(/\\/g, '/') : '';
        if (/\.fspro$/i.test(p)) return { dir: p.substring(0, p.lastIndexOf('/')), tries: tries };
        var g = (function () { return this; })();
        var d = g && g.COINPYBARA_DIR;
        tries.push('COINPYBARA_DIR = "' + d + '"');
        if (d) return { dir: String(d).replace(/\\/g, '/'), tries: tries };
        return { dir: null, tries: tries };
    }

    function readText(path) {
        var f = studio.system.getFile(path);
        if (!f.exists()) throw new Error('Không có file ' + path + ' — chạy menu Unity "FMOD: nối dự án + xuất danh mục" trước.');
        f.open(studio.system.openMode.ReadOnly);
        var t = f.readText(f.size());
        f.close();
        return t;
    }

    function writeText(path, text) {
        var f = studio.system.getFile(path);
        f.open(studio.system.openMode.WriteOnly);
        f.writeText(text);
        f.close();
    }

    function lookup(path) {
        try { return studio.project.lookup(path); } catch (e) { return null; }
    }

    function sameObject(a, b) { return a && b && a.id === b.id; }

    function contains(list, obj) {
        if (!list) return false;
        for (var i = 0; i < list.length; i++) if (sameObject(list[i], obj)) return true;
        return false;
    }

    // ---------- Bus, VCA, bank, thư mục ----------

    function ensureBus(name) {
        var bus = lookup('bus:/' + name);
        if (bus) return bus;
        bus = studio.project.create('MixerGroup');
        bus.name = name;
        bus.output = studio.project.workspace.mixer.masterBus;
        say('Tạo bus ' + name);
        return bus;
    }

    function ensureVca(name, buses) {
        var vca = lookup('vca:/' + name);
        if (!vca) {
            vca = studio.project.create('MixerVCA');
            vca.name = name;
            vca.mixer = studio.project.workspace.mixer;
            say('Tạo VCA ' + name);
        }
        for (var i = 0; i < buses.length; i++) {
            if (contains(buses[i].masters, vca)) continue;
            buses[i].relationships.masters.add(vca);
            say('  VCA ' + name + ' điều khiển bus ' + buses[i].name);
        }
        return vca;
    }

    function ensureBank(name) {
        var bank = lookup('bank:/' + name);
        if (bank) return bank;
        bank = studio.project.create('Bank');
        bank.name = name;
        bank.folder = studio.project.workspace.masterBankFolder;
        say('Tạo bank ' + name);
        return bank;
    }

    function ensureFolder(name) {
        var f = lookup('event:/' + name);
        if (f && f.isOfType('EventFolder')) return f;
        f = studio.project.create('EventFolder');
        f.name = name;
        f.folder = studio.project.workspace.masterEventFolder;
        say('Tạo thư mục sự kiện ' + name);
        return f;
    }

    /** File âm trong Audio Bin: đã nhập (cùng tên) thì dùng lại, chưa thì nhập. */
    function audioFor(clip) {
        var name = clip.path.substring(clip.path.lastIndexOf('/') + 1);
        var a = null;
        try { a = studio.project.workspace.masterAssetFolder.getAsset(name); } catch (e) { a = null; }
        if (a) return a;
        a = studio.project.importAudioFile(clip.path);
        if (!a) throw new Error('Không nhập được file âm ' + clip.path);
        return a;
    }

    // ---------- Sự kiện ----------

    /** Tạo phần bên trong của sự kiện mới: một rãnh, một âm từ 0 tới hết file; nhạc streaming; nhạc lặp có vùng lặp. */
    function fill(ev, def) {
        if (def.clips.length === 0) throw new Error(def.id + ': danh mục không có file âm.');
        if (def.clips.length > 1) say('  ' + def.id + ': danh mục có ' + def.clips.length + ' file — mới dựng file đầu (chọn ngẫu nhiên nhiều file: đợt sau).');
        var clip = def.clips[0];
        var audio = audioFor(clip);
        var music = def.group === 'Music';
        if (music) audio.isStreaming = true;
        var track = ev.addGroupTrack('Audio 1');
        var snd = track.addSound(ev.timeline, 'SingleSound', 0, clip.length);
        snd.audioFile = audio;
        return snd;
    }

    /**
     * Nhạc lặp liền mạch (endCrossfade = 0): vùng lặp phủ cả bài trên dòng thời gian — kiểm cả sự kiện đã có (lần chạy đầu
     * 30/11/2026 dừng giữa chừng ở đây). Tạo thẳng đối tượng LoopRegion: MarkerTrack.addRegion() ở 2.03.15 báo
     * "expects arguments: project, markerTrack" dù gọi đúng như tài liệu.
     */
    function ensureLoop(ev, def) {
        var markers = ev.timeline.markers || [];
        for (var i = 0; i < markers.length; i++) if (markers[i].isOfType('LoopRegion')) return;
        var tracks = ev.markerTracks || [];
        var mt = tracks.length > 0 ? tracks[0] : ev.addMarkerTrack();
        var length = def.clips[0].length;
        var region = studio.project.create('LoopRegion');
        region.name = 'Lặp';
        region.position = 0;
        region.length = length;
        region.timeline = ev.timeline;
        region.markerTrack = mt;
        say('  ' + def.id + ': vùng lặp 0–' + length.toFixed(2) + ' s' + (region.isValid() ? '' : ' (CHƯA HỢP LỆ — xem lại)'));
    }

    /** Tạo hoặc đồng bộ một sự kiện. Trả 'new' / 'moved' / 'kept'. */
    function syncEvent(def, folder, bus, bank) {
        var ev = lookup(def.path);
        var state = 'kept';
        if (!ev) {
            var old = lookup('event:/' + def.id);   // chỗ cũ (Đợt 0)
            if (old && old.isOfType('Event')) {
                old.folder = folder;
                ev = old;
                state = 'moved';
                say('Dời event:/' + def.id + ' → ' + def.path);
            }
        }
        if (!ev) {
            ev = studio.project.workspace.addEvent(def.id, false);   // false = 2D, không có spatializer
            ev.folder = folder;
            fill(ev, def);
            state = 'new';
        }
        if (def.group === 'Music' && def.endCrossfade <= 0) ensureLoop(ev, def);
        // Chỗ đặt + âm lượng 0 dB (game áp âm lượng) — sửa cả sự kiện đã có.
        if (!sameObject(ev.mixerInput.output, bus)) ev.mixerInput.output = bus;
        if (!contains(ev.banks, bank)) ev.relationships.banks.add(bank);
        if (ev.masterTrack.mixerGroup.volume !== 0) ev.masterTrack.mixerGroup.volume = 0;
        return { state: state, event: ev };
    }

    /** Mô tả thực thể (tên thuộc tính / quan hệ) cho AI tra cứu ở các đợt sau. */
    function describe(label, obj) {
        say('### ' + label);
        try { say(obj ? obj.document() : '(null)'); } catch (e) { say('LỖI document(): ' + e); }
    }

    function syncAll() {
        lines = [];
        var where = projectDir();
        if (!where.dir) {
            // Không biết ghi báo cáo vào đâu: hiện thẳng lên màn hình để user chụp gửi AI.
            alert('Coinpybara: không tìm được thư mục dự án FMOD.\n' + where.tries.join('\n') +
                  '\nChạy menu Unity "FMOD: nối dự án + xuất danh mục" rồi Scripts ▸ Reload.');
            return;
        }
        var dir = where.dir;
        var reportPath = dir + '/ai_report.txt';
        var counts = { 'new': 0, moved: 0, kept: 0, failed: 0 };
        var sample = null;
        try {
            say('Coinpybara — FMOD Studio ' + studio.version.productVersion + '.' + studio.version.majorVersion + '.' + studio.version.minorVersion);
            say('Thư mục dự án: ' + dir);
            var catalog = JSON.parse(readText(dir + '/Scripts/coinpybara_catalog.json'));
            say('Danh mục: ' + catalog.sounds.length + ' âm (xuất lúc ' + catalog.exportedAt + ')');

            var buses = {};
            var busNames = ['Music', 'Ambience', 'SFX', 'UI', 'Voice'];
            for (var b = 0; b < busNames.length; b++) buses[busNames[b]] = ensureBus(busNames[b]);
            ensureVca('Music', [buses.Music, buses.Ambience]);
            ensureVca('SFX', [buses.SFX, buses.UI, buses.Voice]);
            var banks = {};
            var folders = {};

            for (var i = 0; i < catalog.sounds.length; i++) {
                var def = catalog.sounds[i];
                try {
                    if (!buses[def.bus]) throw new Error('không có bus ' + def.bus);
                    if (!banks[def.bank]) banks[def.bank] = ensureBank(def.bank);
                    if (!folders[def.folder]) folders[def.folder] = ensureFolder(def.folder);
                    var r = syncEvent(def, folders[def.folder], buses[def.bus], banks[def.bank]);
                    counts[r.state]++;
                    if (r.state === 'new') say('Tạo ' + def.path + ' (bus ' + def.bus + ', bank ' + def.bank + ')');
                    if (!sample && r.state === 'new') sample = r.event;
                } catch (e) {
                    counts.failed++;
                    say('LỖI ' + def.id + ': ' + e);
                }
            }
            say('Sự kiện: tạo ' + counts['new'] + ', dời ' + counts.moved + ', giữ ' + counts.kept + ', lỗi ' + counts.failed);

            studio.project.save();
            say('Đã lưu dự án.');
            studio.project.build();
            say('Đã build bank.');
            if (sample) describe('EventAutomatableProperties (cho Đợt 3)', sample.automatableProperties);
            if (counts.failed === 0) say('XONG');
        } catch (e) {
            say('LỖI: ' + e);
        }
        var ok = lines[lines.length - 1] === 'XONG';
        try {
            writeText(reportPath, lines.join('\n'));
        } catch (e2) {
            alert('Coinpybara: không ghi được ' + reportPath + ' (' + e2 + ')\n' + lines.slice(-6).join('\n'));
            return;
        }
        alert('Coinpybara: ' + (ok ? 'xong' : 'có lỗi') +
              '\nSự kiện: tạo ' + counts['new'] + ', dời ' + counts.moved + ', giữ ' + counts.kept + ', lỗi ' + counts.failed +
              '\nBáo cáo: ' + reportPath +
              (ok ? '\nTrong Unity: FMOD ▸ Refresh Banks rồi mới Play (Unity chưa tự nạp bank vừa build).' : ''));
    }

    return { syncAll: syncAll };
})();

studio.menu.addMenuItem({
    name: 'Coinpybara\\Đồng bộ toàn bộ',
    execute: function () { coinpybara.syncAll(); },
});
