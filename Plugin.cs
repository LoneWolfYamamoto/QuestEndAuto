// QuestEndAuto 1.1.2 (SharpPluginLoader 2.0.0, Monster Hunter: World Iceborne 15.23, build 421810)
//
// Goes through the screens after a quest (the reward screen, GUI class uGUIReward) without the player pressing
// anything, using only the game's own routines.
//
// The reward screen is one GUI, found each frame as [sQuest+0x131D0], sQuest = [exe+SQuestRva] (vtable
// exe+RewardVtRva, alive while (byte[unit+0xC] & 0xE) != 0). Its state is at +0x28F0, the sub-state at +0x28F4.
// That GUI itself grants the zenny, the research points, the HR/MR points and the other results, so this plugin NEVER
// writes the state field; it only does what the player's own button press would do:
//   2 / 5 / 9  (item pages: items L1 / Palico L2 / appraisal L3): only when the game offers "send all" (+0x21AF8 != 0)
//              AND a strict check proves that every remaining entry fits into the item box (per item id: the sum of
//              the counts <= the game's own room for that id and <= 9999 - the stack found by our own read of the box;
//              every new id needs an empty slot of its box category, counted per category). Then it builds the same
//              closure the game's list window builds ({+8 list, +0x10 count, +0x18 grid, +0x20 type, +0x28 gui}) and
//              calls the game's send-all confirm with answer 0 (confirm). Afterwards the list must be empty; if it is
//              not, automation stops for this reward screen ("STOPPED", logged). If the check fails, nothing is done
//              and the page is left to the player (logged). Sells only through SellOverflow (below; on by default).
//   SellOverflow (1.1.0; on by default from 1.1.1): items that do not fit into the item box are sold at the game's price, using
//              the game's own routines:
//              - when the check above fails, the plugin does what the game's send-all does, in the same order, without
//                its "some items could not be sent" message: the game's take-one routine for every entry of the list
//                (the same arguments send-all passes), then the game's after-take routine once (these calls run in one
//                frame, as inside the game's send-all). If that routine says everything left fits nowhere (the game's
//                own test; it then clears +0x21AF8), the rest is sold on a later frame, after every guard below has
//                passed again (as for the next point). If it says the list is done and the list is empty, the game's
//                nextState is called, as send-all does; if items are still in the list, the page is left to the player.
//              - when the game does not offer send-all (+0x21AF8 = 0: nothing left fits), the rest is sold.
//              Selling builds the same closure the game's sell Yes/No keeps ({+8 list, +0x10 count, +0x18 gui}) and calls
//              its confirm with answer 0 (Yes): the game adds the zenny (its own cap 99,999,999) and moves to the next
//              state. Sold only when every entry left is a normal item (not the special kind the game keeps
//              elsewhere), has no room in the box by the game's own count, has a price above 0, and the total is below
//              2^31 (the game adds it as a 32-bit number). Otherwise the page is left to the player. Once per page.
//              Zenny above 99,999,999 is cut by the game, as when the player sells. Works only with SendAllToBox on.
//              If a Yes/No or message opens on an item page after the page was entered and before the plugin acts
//              (the player's own sell prompt, also answered "No"), nothing is taken or sold by SellOverflow on that
//              page and the page is left to the player (send-all of a page where everything fits works as in 1.0.0).
//   3 / 6 / 10 (empty page, waiting): the game's decide callback (gui, 0, 0) once per entry of the state.
//   8          (appraisal): the same decide once, only at sub-state 0 (it starts the appraisal; the game rolls it).
//   0xC-0x2D   (zenny, research points, gauges, notices): writes 0.0f to the hold-timer limit gui+0x16C84, which is
//              what pressing decide does in the hold sub-state of these screens; the animations and every grant still
//              run in the game's code. The limit is written as soon as the screen sets it (no StableFrames wait).
//   0x10/0x11  (HR / MR gauge, FastForwardGauges): in sub-state 4 also the int gui+0x17600 (the step the game's gauge
//              fill adds to the shown points on each call) is set to "save-data points - shown points", so the game's
//              own fill code reaches the final value on its next call. Its clamp to the save data, the rank-up
//              animations and the rank caps still run in the game's code; the gauge screens grant nothing themselves.
//              The game code this relies on is checked at load; if it differs, only this feature is off.
//   0x2E       (result list): the game's nextState once (what decide does there).
//   0x33       (multiplayer contribution page): nextState once, only if SkipContribution.
//   Never touched: 0, 1, 4, 7, 0xB, 0x2F-0x32, 0x34-0x3D; 2/5/9 only as above; 8 only as above.
//   Not shortened: the zenny and research point count animations, the screens' intro animations, the rank-up
//   animations, the opening of the screen (state 0) and the autosave (0x3A).
// Guards before any action: build 421810 (PE timestamp 0x66D13CB6); the code of every game function used or relied
// on (start bytes, or a SHA-256 hash of a longer range) and five vtable slots; the screen not hidden (+0x28FC == 0);
// the GUI open (+0x1D04 == 2); the GUI has the input focus (+0x22C1 or +0x22C2 set, +0x229C bit 10 clear); except for
// the two plain writes of 0xC-0x2D, the state unchanged for StableFrames frames AND StableMs milliseconds (frames
// alone get shorter at a high frame rate); on the item pages 2 / 5 / 9 and the appraisal page 8 sub 0, the game's own
// "page animation finished" test true for StableFrames frames and StableMs ms (the game ignores decide before that);
// the item list window uGUIRewardsList closed (its +0x1D04 == 0 and no pending open request, bit 0x10 of +0x2298) - if
// that window cannot be found or read, nothing is done on the item pages 2-10; on the pages 2-10 also no pending GUI
// request (qword sMhGUI+0xBD68), no queued Yes/No or message request (qword sMhGUI+0x8F60) and no message / Yes-No
// window queued or open (byte sMhGUI+0x146C0), so that send-all never runs while the sell Yes/No is still queued; at
// most one action per frame (SellOverflow's taking is one action of several calls, as inside the game's send-all);
// everything runs in OnUpdate (the game thread).
// Joining a reward screen in the middle (plugin loaded or switched back on while the screen is open): if the first
// state seen is 2 or later, the item pages 2 / 5 / 9 of that screen are left to the player, and the one-time action of
// that first state (decide, appraisal, nextState) is not done; the hold timer and the later states are handled as
// usual. "STOPPED" and "page left to the player" are also kept in a process-wide record (AppDomain data, a string:
// screen address | quest id | level) that survives a reload of this plugin into a new load context; it is restored only
// for the same screen address and quest id, and cleared when no reward screen is seen any more. A menu mod that
// switches this plugin by muting its events simply stops OnUpdate from being called; if OnUpdate was not called for
// more than 2 s, the screen being watched is ended in the log and is started again on the next frame.
// Every read goes through ReadProcessMemory on the own process; the two writes (the timer limit, a float, and the gauge
// fill step, an int, 4 bytes each) through WriteProcessMemory. The state field (+0x28F0) and the sub-state (+0x28F4)
// are never written.
// With WriteLog on, the own log (<plugin folder>\logs) has every state change, every action, the list contents, the box
// check and the reward values from the GUI and from the save data (ud+0x94 zenny, +0x98 research points, +0x9C HR
// points, +0xD8 MR points) before and after, so it can be checked that nothing was lost. With WriteLog off (the default)
// no file or folder is created; a few lines (loaded, page left to the player, sold with SellOverflow, STOPPED, errors) go to the
// SharpPluginLoader log.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using SharpPluginLoader.Core;
using SharpPluginLoader.Core.Configuration;

namespace QuestEndAuto
{
    public class Config : IConfig
    {
        public string Name { get; set; } = "QuestEndAuto";
        public string Version { get; set; } = "1";
        // false: does nothing on the reward screens (no reads, no actions). Checked on every frame, so a menu mod can switch
        // it while the game runs; the file itself is read when the game starts. A menu mod that switches this plugin by
        // muting its events does not change this field (OnUpdate is then simply not called).
        public bool Enabled { get; set; } = true;
        // Item pages (2 / 5 / 9): send everything to the item box when the strict box check passes.
        public bool SendAllToBox { get; set; } = true;
        // Item pages (2 / 5 / 9): items that do not fit into the item box are sold at the game's price instead of leaving
        // the page to the player (see the header). On by default (1.1.1). Works only while SendAllToBox is on.
        public bool SellOverflow { get; set; } = true;
        // Zenny / research point / gauge / notice screens (0xC-0x2D) and the result list (0x2E).
        public bool SkipMoneyScreens { get; set; } = true;
        // The multiplayer contribution page (0x33).
        public bool SkipContribution { get; set; } = true;
        // HR / MR gauge screens (0x10 / 0x11): the game's own gauge fill reaches the final value in one frame (writes the
        // fill step gui+0x17600). Grants nothing; the rank-up animations still play.
        public bool FastForwardGauges { get; set; } = true;
        // Frames a state must stay unchanged before acting (1 - 600). On the item pages and the appraisal page the game's
        // "animation finished" test must also have been true for this many frames in a row. Not used for the hold timer
        // and the gauge step of 0xC-0x2D (plain writes, see the header).
        public int StableFrames { get; set; } = 12;
        // Milliseconds a state must stay unchanged before acting, on top of StableFrames (0 - 10000). The same applies
        // to the "animation finished" test. Keeps the wait from getting shorter at a high frame rate.
        public int StableMs { get; set; } = 200;
        // Write the own log file (<plugin folder>\logs). Off: no log file or folder is created.
        public bool WriteLog { get; set; } = false;
    }

    internal struct Snap
    {
        public int State, Sub, Saved, Phase;
        public byte Hidden, In1, In2, Offered, PraiseOn, B21AB0;
        public uint F229C;
        public int Mode, PerPage, Page, Pages, PraiseCount, ResultRows;
        public float Elapsed, Limit;
        public int Zenny, Points, Hr, Mr;
    }

    internal struct UdVals
    {
        public bool Ok;
        public int Zenny, Points, Hr, Mr;
    }

    internal struct Entry
    {
        public int Index;
        public uint Id;
        public int Count;
    }

    public unsafe class Plugin : IPlugin
    {
        public string Name => "QuestEndAuto";
        public string Author => "LoneWolfYamamoto";
        private const string Ver = "1.1.2";
        private const uint Build421810 = 0x66D13CB6;

        // ---------- exe offsets (base 0x140000000) ----------
        private const long SQuestRva = 0x500ED30;          // sQuest*
        private const long SMhGuiRva = 0x51C4640;          // sMhGUI*
        private const long SUserDataRva = 0x5013950;       // sUserData*
        private const long RewardVtRva = 0x347E8D8;        // uGUIReward vtable
        private const long RewardsListVtRva = 0x2FAD8F0;   // uGUIRewardsList vtable (the item list window of send-all)
        private const long SendAllCallableVtRva = 0x347FF48; // the send-all confirm callable (slot 2 = FnSendAll)
        private const long FnUpdateRva = 0x1EB62C0;        // uGUIReward per-frame update (only checked, never called)
        private const long FnRewardDtiRva = 0x1E99CF0;     // uGUIReward GetDTI (only checked)
        private const long FnListDtiRva = 0x556520;        // uGUIRewardsList GetDTI (only checked)
        private const long FnSendAllRva = 0x1E93390;       // send-all confirm (closure, unused, int* answer)
        // SellOverflow (1.1.0)
        private const long SellCallableVtRva = 0x347FF78;  // the sell Yes/No callable of the item pages (slot 2 = FnSellRva)
        private const long FnSellRva = 0x1E93290;          // sell confirm (closure, unused, int* answer)
        private const long FnTakeOneRva = 0x1EAA730;       // take one entry into the box (what send-all calls per entry)
        private const long FnAfterTakeRva = 0x1EAA000;     // after taking (what send-all calls once); returns 0 = what is left fits nowhere
        private const long FnSpecialRva = 0x1898020;       // the special kind of item the game keeps elsewhere (not sold)
        private const long FnPriceRva = 0x1897800;         // sell price of an item id
        private const long FnMoneyAddRva = 0x1349990;      // adds zenny with the cap (only checked)
        private const long SendAllTakeCallRva = 0x1E93419, SendAllAfterCallRva = 0x1E93444; // send-all's calls of the two above
        private const long SellSpecialCallRva = 0x1E932D6, SellPriceCallRva = 0x1E932E4, SellMoneyCallRva = 0x1E93337, SellNextCallRva = 0x1E93340;
        private const long FnDecideRva = 0x1E94060;        // grid decide callback (gui, cursor, 0)
        private const long FnNextRva = 0x1EACE10;          // nextState(gui)
        private const long FnCapacityRva = 0x1897090;      // room in the item box for (id, 1)
        private const long FnCategoryRva = 0x1897610;      // box category of an item id
        private const long FnAnimDoneRva = 0x2353C00;      // "current GUI animation finished" test (only checked; AnimDone does the same test)
        private const long FnAnimGetRva = 0x49F570;        // uGUIReward vtable slot 0x1D8, the current animation getter (only checked)
        // gauge screens (only checked; the plugin writes one field, see the header)
        private const long FnUdGetRva = 0x1B8DBB0;         // sUserData -> current save slot (the getter the gauge code calls; Ud() reads the same fields)
        private const long UpdateJtRva = 0x1EB8E5C;        // the update's jump table by state
        private const long HrCallRva = 0x1EB7176, MrCallRva = 0x1EB7183; // the update's case 0x10 / 0x11: mov rcx,rdi; call handler
        private const long HrHandlerRva = 0x1EA6060, MrHandlerRva = 0x1EA7380; // the HR / MR gauge handlers
        private const long HrFillRva = 0x1EA6343, MrFillRva = 0x1EA7663; // their sub-state 4 (fill)
        private const long HrJtRva = 0x1EA6954, MrJtRva = 0x1EA7CA4;     // their jump tables by sub-state

        // ---------- sMhGUI fields ----------
        private const int GuiReqCount = 0xBD68;            // qword: queued GUI open requests (list window of send-all)
        private const int GuiMsgReqCount = 0x8F60;         // qword: queued Yes/No / message requests (sell confirmation)
        private const int GuiMsgBusy = 0x146C0;            // byte: the message window has a queued or open message
        private const int GuiMsgWindow = 0x13D60;          // the system message window (only read for the log)

        private const long GapMs = 2000;                   // OnUpdate not called for longer: the watched screen is ended
        private const string HandsOffKey = "QuestEndAuto.HandsOff"; // process-wide record (AppDomain data, a string)

        // ---------- uGUIReward fields ----------
        private const int OffAlive = 0x0C, OffGuiPhase = 0x1D04, OffFlags2298 = 0x2298, OffInputFlags = 0x229C;
        private const int OffInput1 = 0x22C1, OffInput2 = 0x22C2;
        private const int OffState = 0x28F0, OffSub = 0x28F4, OffSaved = 0x28F8, OffHidden = 0x28FC;
        private const int OffGrid1 = 0x2A08, OffGrid2 = 0x2A10, OffGrid3 = 0x2A18;
        private const int OffMode = 0x2A48, OffPerPage = 0x2A4C, OffPage = 0x2A68, OffPages = 0x2A6C;
        private const int OffL1 = 0x2A70, OffL2 = 0xC6B8, OffL3 = 0xCCF8, EntrySize = 0x28;
        private const int OffResultRows = 0x16C68, OffTimerElapsed = 0x16C80, OffTimerLimit = 0x16C84;
        private const int OffZenny = 0x17604, OffPoints = 0x17678, OffHr = 0x17738, OffMr = 0x177C8;
        private const int OffPraiseOn = 0x21889, OffPraiseCount = 0x219B0, Off21AB0 = 0x21AB0, OffOffered = 0x21AF8;
        private const int OffStep = 0x17600;               // int: the fill step of the gauge screens (written for 0x10 / 0x11 only)
        // HR gauge (0x10) / MR gauge (0x11): points shown, rank shown, level start, next level, rank-up flag, panel widget
        private const int OffHrShown = 0x17750, OffHrRank = 0x1773C, OffHrStart = 0x1774C, OffHrNext = 0x17748, OffHrFlag = 0x17754, OffHrPanel = 0x176D0;
        private const int OffMrShown = 0x177E0, OffMrRank = 0x177CC, OffMrStart = 0x177DC, OffMrNext = 0x177D8, OffMrFlag = 0x177E4, OffMrPanel = 0x17760;
        private const int OffZennyW = 0x17610, OffPointsW = 0x17688; // widgets of 0xC / 0xD (only read for the log)
        private const int OffWidgetFrame = 0x1A0;          // float: a widget's current animation frame (only read for the log)
        // the autosave job of 0x3A (only read for the log): kind, sub-state, timeout, minimum time left
        private const int OffJobKind = 0x21AC0, OffJobSub = 0x21ADC, OffJobTimeout = 0x21AF0, OffJobMin = 0x21AF4;

        // A piece of game code this plugin calls or relies on, checked at load. Short start patterns are compared byte for
        // byte; longer ranges are compared by the SHA-256 hash of the same range, so the plugin does not carry those bytes.
        private sealed class Code
        {
            public readonly string Name;
            public readonly long Rva;
            private readonly byte[] _bytes;    // the expected bytes, or null when the range is checked by its hash
            private readonly int _length;
            private readonly byte[] _sha256;

            public Code(string name, long rva, byte[] bytes) { Name = name; Rva = rva; _bytes = bytes; _length = bytes.Length; }

            public Code(string name, long rva, int length, string sha256)
            {
                Name = name; Rva = rva; _length = length; _sha256 = Convert.FromHexString(sha256);
            }

            // true when the code at exe + Rva is as expected; "found" says what is there (for the log)
            public bool Matches(long exe, out string found)
            {
                var b = new byte[_length];
                if (!ReadBytes(exe + Rva, b, b.Length)) { found = "cannot be read"; return false; }
                if (_bytes != null)
                {
                    found = BitConverter.ToString(b);
                    return b.AsSpan().SequenceEqual(_bytes);
                }
                var h = SHA256.HashData(b);
                found = "SHA-256 " + Convert.ToHexString(h);
                return h.AsSpan().SequenceEqual(_sha256);
            }
        }

        private static readonly Code[] Funcs =
        {
            new("send-all confirm", FnSendAllRva, new byte[] { 0x48, 0x8B, 0xC4, 0x53, 0x48, 0x81, 0xEC, 0xD0, 0x00, 0x00, 0x00, 0x41, 0x83, 0x38, 0x00 }),
            new("decide", FnDecideRva, new byte[] { 0x40, 0x53, 0x48, 0x83, 0xEC, 0x40, 0x8B, 0x81, 0xF0, 0x28, 0x00, 0x00, 0x48, 0x8B, 0xD9, 0x83, 0xC0, 0xFE, 0x83, 0xF8, 0x08 }),
            new("nextState", FnNextRva, new byte[] { 0x40, 0x57, 0x48, 0x83, 0xEC, 0x30, 0x8B, 0x81, 0xF0, 0x28, 0x00, 0x00, 0x48, 0x8B, 0xF9, 0x83, 0xF8, 0x3C }),
            new("box room", FnCapacityRva, new byte[] { 0x89, 0x4C, 0x24, 0x08, 0x53, 0x55, 0x57, 0x41, 0x56, 0x48, 0x83, 0xEC, 0x38, 0x8B, 0xDA, 0xE8, 0x6C, 0x05, 0x00, 0x00 }),
            new("box category", FnCategoryRva, new byte[] { 0x40, 0x53, 0x48, 0x83, 0xEC, 0x20, 0x8B, 0xD9, 0x85, 0xC9, 0x74, 0x30, 0x83, 0xF9, 0xFF, 0x74, 0x2B }),
            new("reward update", FnUpdateRva, new byte[] { 0x40, 0x57, 0x48, 0x81, 0xEC, 0x50, 0x01, 0x00, 0x00, 0x80, 0xB9, 0xFC, 0x28, 0x00, 0x00, 0x00 }),
            // the whole decision part of the animation finished test (up to the dl == 1 branch), because AnimDone does the
            // same test with its own reads
            new("animation finished test", FnAnimDoneRva, 140, "665CFE7A505F8C41AE024907BD3256B2136A12AE352DCE312A118087152F70F7"),
            new("animation getter", FnAnimGetRva, new byte[] { 0x48, 0x8B, 0x81, 0xE0, 0x02, 0x00, 0x00, 0xC3 }),
        };

        // SellOverflow only: a difference here switches off that feature, not the plugin
        private static readonly Code[] SellCode =
        {
            new("sell confirm", FnSellRva, Hex("41 57 48 83 EC 30 41 83 38 00 4C 8B F9 0F 85")),
            new("take one", FnTakeOneRva, Hex("40 53 55 56 57 48 83 EC 28 48 8B 7C 24 78 4C 89")),
            new("after take", FnAfterTakeRva, Hex("48 89 5C 24 08 48 89 6C 24 18 48 89 74 24 20 48")),
            new("special item test", FnSpecialRva, Hex("48 83 EC 28 85 C9 74 2F 83 F9 FF 74 2A 48 8B 05")),
            new("sell price", FnPriceRva, Hex("48 83 EC 28 8B D1 48 8B 0D F3 A7 77 03 48 85 C9")),
            new("zenny add", FnMoneyAddRva, Hex("48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 20 48")),
        };
        // (call site, expected target): send-all and sell call what the plugin calls / relies on
        private static readonly (string name, long siteRva, long targetRva)[] SellCalls =
        {
            ("send-all calls take one", SendAllTakeCallRva, FnTakeOneRva),
            ("send-all calls after take", SendAllAfterCallRva, FnAfterTakeRva),
            ("sell calls the special item test", SellSpecialCallRva, FnSpecialRva),
            ("sell calls the sell price", SellPriceCallRva, FnPriceRva),
            ("sell calls zenny add", SellMoneyCallRva, FnMoneyAddRva),
            ("sell calls nextState", SellNextCallRva, FnNextRva),
        };

        private static readonly (string name, long slotRva, long expectRva)[] Slots =
        {
            ("uGUIReward vtable slot 81 (update)", RewardVtRva + 0x288, FnUpdateRva),
            ("uGUIReward vtable slot 4 (GetDTI)", RewardVtRva + 0x20, FnRewardDtiRva),
            ("send-all callable slot 2 (confirm)", SendAllCallableVtRva + 0x10, FnSendAllRva),
            ("uGUIRewardsList vtable slot 4 (GetDTI)", RewardsListVtRva + 0x20, FnListDtiRva),
            ("uGUIReward vtable slot 59 (current animation getter)", RewardVtRva + 0x1D8, FnAnimGetRva),
        };

        private static byte[] Hex(string s) => Convert.FromHexString(s.Replace(" ", ""));

        // FastForwardGauges: the game code it relies on. If one differs, only FastForwardGauges is off.
        private static readonly Code[] GaugeCode =
        {
            // the whole sub-state 4 (fill) of the HR gauge handler, up to the gauge update
            new("HR gauge fill (state 0x10 sub-state 4)", HrFillRva, 259, "C152486B781ECA8F41718C4E176711384DE9A9FDEA2FCDD6601B63FB3D37F10B"),
            // the same for the MR gauge (ud+0xD8, shown +0x177E0, next +0x177D8, flag +0x177E4)
            new("MR gauge fill (state 0x11 sub-state 4)", MrFillRva, 260, "10863AC1966819A686E5BD2D317624C969EC2D3B1A04B82906D8B4086C52DDCA"),
            // the start of both handlers, up to "sub-state = [rcx+0x28F4]"
            new("HR gauge handler start", HrHandlerRva, Hex("4C 8B DC 49 89 5B 10 49 89 6B 18 57 48 81 EC A0 00 00 00 8B 81 F4 28 00 00 48 8B D9")),
            new("MR gauge handler start", MrHandlerRva, Hex("4C 8B DC 49 89 5B 10 49 89 6B 18 57 48 81 EC A0 00 00 00 8B 81 F4 28 00 00 48 8B D9")),
            // the update's case 0x10 / 0x11: mov rcx,rdi; call the HR / MR gauge handler
            new("update case 0x10 (call HR gauge)", HrCallRva, Hex("48 8B CF E8 E2 EE FE FF")),
            new("update case 0x11 (call MR gauge)", MrCallRva, Hex("48 8B CF E8 F5 01 FF FF")),
            // the save-slot getter the fill code calls: [sUserData+0xA8] + [sUserData+0xA0] * 0x26CC00 (as in Ud())
            new("save slot getter", FnUdGetRva, Hex("48 63 81 A0 00 00 00 48 69 C0 00 CC 26 00 48 03 81 A8 00 00 00 C3")),
        };

        // jump-table entries (dwords, RVAs) that lead to the code above
        private static readonly (string name, long rva, uint expect)[] GaugeJumps =
        {
            ("update jump table entry 0x10", UpdateJtRva + 0x10 * 4, (uint)HrCallRva),
            ("update jump table entry 0x11", UpdateJtRva + 0x11 * 4, (uint)MrCallRva),
            ("HR gauge jump table entry 4", HrJtRva + 4 * 4, (uint)HrFillRva),
            ("MR gauge jump table entry 4", MrJtRva + 4 * 4, (uint)MrFillRva),
        };

        // Kept in the usual form (a private field "_config" with a public bool "Enabled"): a menu mod may bind to these
        // names by reflection, so keep them.
        private Config _config;
        private bool _ready;
        private bool _gaugeOk;             // the code FastForwardGauges relies on is as checked
        private long _exe, _exeEnd;
        private uint _stamp;

        private delegate* unmanaged<nint, nint, nint, void> _fnSendAll;
        private delegate* unmanaged<nint, uint, ulong, void> _fnDecide;
        private delegate* unmanaged<nint, void> _fnNext;
        private delegate* unmanaged<int, int, ulong> _fnCapacity;
        private delegate* unmanaged<int, int> _fnCategory;
        private bool _sellOk;              // the code SellOverflow relies on is as checked
        private delegate* unmanaged<nint, nint, nint, void> _fnSell;
        private delegate* unmanaged<nint, uint, ulong, nint, uint, nint, uint, void> _fnTakeOne;
        private delegate* unmanaged<nint, nint, uint, nint, uint, byte, ulong> _fnAfterTake;
        private delegate* unmanaged<int, ulong> _fnSpecial;
        private delegate* unmanaged<int, int> _fnPrice;

        // ---------- safe memory access (own process) ----------
        [DllImport("kernel32.dll", SetLastError = false)]
        private static extern bool ReadProcessMemory(IntPtr process, IntPtr address, void* buffer, nint size, out nint done);
        [DllImport("kernel32.dll", SetLastError = false)]
        private static extern bool WriteProcessMemory(IntPtr process, IntPtr address, void* buffer, nint size, out nint done);
        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();
        private static readonly IntPtr Self = new(-1); // GetCurrentProcess() pseudo handle

        private static bool Plausible(long p) => p >= 0x10000 && p < 0x7FFF_FFFF_0000;

        private static bool R<T>(long address, out T value) where T : unmanaged
        {
            value = default;
            if (!Plausible(address)) return false;
            T v;
            if (!ReadProcessMemory(Self, new IntPtr(address), &v, sizeof(T), out var n) || n != sizeof(T)) return false;
            value = v;
            return true;
        }

        private static long P(long address) => R(address, out long v) ? v : 0;

        private static bool ReadBytes(long address, byte[] buf, int len)
        {
            if (!Plausible(address) || len <= 0 || len > buf.Length) return false;
            fixed (byte* p = buf) return ReadProcessMemory(Self, new IntPtr(address), p, len, out var n) && n == len;
        }

        private static bool WriteFloat(long address, float value)
        {
            if (!Plausible(address)) return false;
            float v = value;
            return WriteProcessMemory(Self, new IntPtr(address), &v, sizeof(float), out var n) && n == sizeof(float);
        }

        private static bool WriteInt(long address, int value)
        {
            if (!Plausible(address)) return false;
            int v = value;
            return WriteProcessMemory(Self, new IntPtr(address), &v, sizeof(int), out var n) && n == sizeof(int);
        }

        // ---------- own log ----------
        private readonly object _logLock = new();
        private StreamWriter _w;
        private string _logPath;

        private void OpenLog()
        {
            lock (_logLock)
            {
                if (_w != null) return;
                try
                {
                    var exe = Process.GetCurrentProcess().MainModule?.FileName;
                    var root = exe != null ? Path.GetDirectoryName(exe) : Environment.CurrentDirectory;
                    var dir = Path.Combine(root, "nativePC", "plugins", "CSharp", "QuestEndAuto", "logs");
                    Directory.CreateDirectory(dir);
                    _logPath = Path.Combine(dir, $"QuestEndAuto_{DateTime.Now:yyyy-MM-dd_HHmmss}.log");
                    var fs = new FileStream(_logPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                    _w = new StreamWriter(fs, new UTF8Encoding(false)) { AutoFlush = true };
                }
                catch (Exception e) { _w = null; try { Log.Warn($"[QuestEndAuto] could not open its own log file: {e.Message}"); } catch { } }
            }
        }

        private void Write(string s)
        {
            lock (_logLock)
            {
                try { _w?.WriteLine($"{DateTime.Now:HH:mm:ss.fff} [{_frame}] {s}"); } catch { }
            }
        }

        // ---------- start ----------
        public PluginData Initialize() => new PluginData();

        public void OnImGuiFreeRender() => EmbeddedModMenu.EmbeddedMenu.Draw();

        public void OnLoad()
        {
            EmbeddedModMenu.EmbeddedMenu.Attach(this);
            try
            {
                bool readOk = true;
                try { _config = ConfigManager.GetConfig<Config>(this) ?? new Config(); }
                catch (Exception e)
                {
                    readOk = false;
                    try { Log.Warn($"[QuestEndAuto] could not read the config, using defaults: {e.Message}"); } catch { }
                    _config = new Config();
                }
                if (readOk)
                {
                    try { ConfigManager.SaveConfig<Config>(this); } // writes the file with defaults on first run
                    catch { }
                }
                // Take the config out of SharpPluginLoader's cache: when it unloads a plugin it re-saves the cached
                // config typed as IConfig, which would cut the file down to Name and Version.
                try
                {
                    var f = typeof(ConfigManager).GetField("Configs", BindingFlags.NonPublic | BindingFlags.Static);
                    if (f?.GetValue(null) is System.Collections.IDictionary d)
                    {
                        var key = Author + ":" + Name;
                        if (d.Contains(key)) d.Remove(key);
                    }
                }
                catch { }
                _config.StableFrames = Math.Clamp(_config.StableFrames, 1, 600);
                _config.StableMs = Math.Clamp(_config.StableMs, 0, 10000);
                if (_config.WriteLog) OpenLog();

                try
                {
                    var m = Process.GetCurrentProcess().MainModule;
                    if (m != null) { _exe = m.BaseAddress.ToInt64(); _exeEnd = _exe + m.ModuleMemorySize; }
                }
                catch { _exe = 0; }
                if (_exe != 0 && R(_exe + 0x3C, out int lfanew) && lfanew > 0 && lfanew < 0x1000 && R(_exe + lfanew + 8, out uint ts))
                    _stamp = ts;

                var checks = new StringBuilder();
                bool ok = _exe != 0 && _stamp == Build421810;
                if (ok)
                {
                    foreach (var c in Funcs)
                    {
                        bool same = c.Matches(_exe, out var found);
                        checks.Append($"; {c.Name} exe+0x{c.Rva:X} {(same ? "ok" : "DIFFERENT: " + found)}");
                        ok &= same;
                    }
                    foreach (var (name, slot, expect) in Slots)
                    {
                        long v = P(_exe + slot);
                        bool same = v == _exe + expect;
                        checks.Append($"; {name} {(same ? "ok" : $"DIFFERENT: 0x{v:X}")}");
                        ok &= same;
                    }
                }
                // FastForwardGauges only: a difference here switches off that feature, not the plugin
                bool gauge = ok;
                if (ok)
                {
                    foreach (var c in GaugeCode)
                    {
                        bool same = c.Matches(_exe, out var found);
                        checks.Append($"; {c.Name} exe+0x{c.Rva:X} {(same ? "ok" : "DIFFERENT: " + found)}");
                        gauge &= same;
                    }
                    foreach (var (name, rva, expect) in GaugeJumps)
                    {
                        bool read = R(_exe + rva, out uint v);
                        bool same = read && v == expect;
                        checks.Append($"; {name} {(same ? "ok" : read ? $"DIFFERENT: 0x{v:X}" : "cannot be read")}");
                        gauge &= same;
                    }
                }
                _gaugeOk = gauge;
                bool sell = ok;
                if (ok)
                {
                    foreach (var c in SellCode)
                    {
                        bool same = c.Matches(_exe, out var found);
                        checks.Append($"; {c.Name} exe+0x{c.Rva:X} {(same ? "ok" : "DIFFERENT: " + found)}");
                        sell &= same;
                    }
                    foreach (var (name, site, target) in SellCalls)
                    {
                        bool read = R(_exe + site, out byte op) & R(_exe + site + 1, out int rel);
                        bool same = read && op == 0xE8 && site + 5 + rel == target;
                        checks.Append($"; {name} {(same ? "ok" : read ? $"DIFFERENT: {op:X2} -> exe+0x{site + 5 + rel:X}" : "cannot be read")}");
                        sell &= same;
                    }
                    long slot = P(_exe + SellCallableVtRva + 0x10);
                    bool slotSame = slot == _exe + FnSellRva;
                    checks.Append($"; sell callable slot 2 (confirm) {(slotSame ? "ok" : $"DIFFERENT: 0x{slot:X}")}");
                    sell &= slotSame;
                }
                _sellOk = sell;
                if (sell)
                {
                    _fnSell = (delegate* unmanaged<nint, nint, nint, void>)(_exe + FnSellRva);
                    _fnTakeOne = (delegate* unmanaged<nint, uint, ulong, nint, uint, nint, uint, void>)(_exe + FnTakeOneRva);
                    _fnAfterTake = (delegate* unmanaged<nint, nint, uint, nint, uint, byte, ulong>)(_exe + FnAfterTakeRva);
                    _fnSpecial = (delegate* unmanaged<int, ulong>)(_exe + FnSpecialRva);
                    _fnPrice = (delegate* unmanaged<int, int>)(_exe + FnPriceRva);
                }
                if (ok)
                {
                    _fnSendAll = (delegate* unmanaged<nint, nint, nint, void>)(_exe + FnSendAllRva);
                    _fnDecide = (delegate* unmanaged<nint, uint, ulong, void>)(_exe + FnDecideRva);
                    _fnNext = (delegate* unmanaged<nint, void>)(_exe + FnNextRva);
                    _fnCapacity = (delegate* unmanaged<int, int, ulong>)(_exe + FnCapacityRva);
                    _fnCategory = (delegate* unmanaged<int, int>)(_exe + FnCategoryRva);
                }
                _ready = ok;

                string state = _stamp != Build421810 ? "OFF (exe is not build 421810)" : ok ? "ready" : "OFF (start bytes or vtable differ)";
                string gaugeState = !ok ? "off" : !_config.FastForwardGauges ? "off (setting)" : _gaugeOk ? "on" : "OFF (gauge code differs)";
                string sellState = !ok ? "off" : !_config.SellOverflow ? "off (setting)" : _sellOk ? "on" : "OFF (sell code differs)";
                var msg = $"loaded {Ver}: {state}; gauge fast-forward {gaugeState}; exe=0x{_exe:X}-0x{_exeEnd:X} timestamp=0x{_stamp:X8}{checks}; " +
                          $"settings: Enabled={_config.Enabled} SendAllToBox={_config.SendAllToBox} SkipMoneyScreens={_config.SkipMoneyScreens} " +
                          $"SkipContribution={_config.SkipContribution} FastForwardGauges={_config.FastForwardGauges} StableFrames={_config.StableFrames} " +
                          $"StableMs={_config.StableMs} WriteLog={_config.WriteLog} SellOverflow={_config.SellOverflow}; sell overflow {sellState}; " +
                          $"log file={_logPath}; hands-off record at load: {GetHandsOff() ?? "(none)"}";
                try { Log.Info($"[QuestEndAuto] loaded {Ver}: {state}; gauge fast-forward {gaugeState}; sell overflow {sellState}"); } catch { }
                Write(msg);
            }
            catch (Exception e)
            {
                _ready = false;
                try { Log.Warn($"[QuestEndAuto] load failed, plugin off: {e.Message}"); } catch { }
                Write($"load failed, plugin off: {e.GetType().Name}: {e.Message}");
            }
        }

        public void OnUnload()
        {
            EmbeddedModMenu.EmbeddedMenu.Detach();
            try
            {
                if (_gui != 0) EndGui("plugin unloaded");
                Write("unload");
            }
            catch { }
            lock (_logLock)
            {
                try { _w?.Dispose(); } catch { }
                _w = null;
            }
        }

        // ---------- per reward screen ----------
        private long _frame;
        private bool _threadLogged;
        private long _gui;                 // the reward screen being watched
        private long _guiSince;
        private int _lastState = -1, _lastSub = -1;
        private long _stateSince;
        private int _stable;
        private bool _stopped;             // automation stopped for this reward screen
        private bool _did8;                // the appraisal decide was done
        private bool _actedThisState;      // the one decide / nextState of this state entry was done
        private int _timerWrites;
        private long _nextCheckFrame;
        private string _lastCheckMsg, _lastBlockMsg, _lastNoteMsg;
        private int _actions;
        private UdVals _udStart, _udLast;
        private Snap _last;
        private string _lastListInfo, _lastListKey;
        private bool _readFailLogged;
        private long _nowMs, _lastCallMs;  // Environment.TickCount64 of this / the previous OnUpdate
        private long _stateSinceMs;
        private int _animOk;               // frames in a row the game's "animation finished" test was true
        private long _animOkSinceMs;
        private string _animInfo;
        private int _qid;
        private bool _firstSnap;           // the first state of this screen has not been seen yet
        private int _firstState = -1;
        private bool _midScreen;           // first seen in state 2 or later: item pages left to the player
        private int _leftPage = -1;        // restored from the hands-off record: this item page stays with the player
        private bool _mayHaveRecord = true; // a hands-off record may exist (a previous instance may have left one)
        private long _guiSinceMs;          // when the watched screen was found
        private int _lastPhase = -1;       // the GUI phase last seen (+0x1D04)
        private int _stepWrites;           // gauge fill step writes in this state
        private int _stepWritesAll;        // ... on this screen
        private int _timerLogged;          // detailed hold-timer lines written in this state (capped)
        private int _lastJobSub = int.MinValue; // the save job's sub-state last seen in 0x3A
        private readonly StringBuilder _stateTimes = new(); // time spent in each state of this screen
        private int _errors;               // errors caught in OnUpdate (their log lines are rate-limited)

        public void OnUpdate(float deltaTime)
        {
            EmbeddedModMenu.EmbeddedMenu.Update();
            _frame++;
            try
            {
                long now = Environment.TickCount64;
                long gap = _lastCallMs == 0 ? 0 : now - _lastCallMs;
                _lastCallMs = now;
                _nowMs = now;
                if (!_threadLogged) { _threadLogged = true; Write($"first OnUpdate on thread {GetCurrentThreadId()}"); }
                if (gap > GapMs)
                {
                    Write($"OnUpdate was not called for {gap} ms (events muted by a menu mod, or the game stalled)");
                    // A new reward screen may sit at the same address by now, and the save data may have changed meanwhile:
                    // end the watched screen here; the next frame starts it again (as a screen joined in the middle).
                    if (_gui != 0) EndGui($"OnUpdate was not called for {gap} ms; the save data change below may include changes made meanwhile");
                }
                if (!_ready || _config == null) return;
                if (!_config.Enabled)
                {
                    if (_gui != 0) EndGui("Enabled was switched off");
                    return;
                }
                Tick();
            }
            catch (Exception e)
            {
                // written the first 3 times, then every 1000th time (never every frame)
                int n = ++_errors;
                if (n <= 3 || n % 1000 == 0)
                {
                    Write($"error in OnUpdate (#{n}): {e.GetType().Name}: {e.Message}");
                    try { Log.Warn($"[QuestEndAuto] error in OnUpdate (#{n}): {e.GetType().Name}: {e.Message}"); } catch { }
                }
            }
        }

        private void Tick()
        {
            long sq = P(_exe + SQuestRva);
            long gui = Plausible(sq) ? P(sq + 0x131D0) : 0;
            bool valid = Plausible(gui) && P(gui) == _exe + RewardVtRva && R(gui + OffAlive, out byte alive) && (alive & 0xE) != 0;
            if (!valid)
            {
                if (_gui != 0) EndGui(gui == 0 ? "screen pointer cleared" : "screen closed");
                if (_mayHaveRecord) ClearHandsOff("no reward screen is open any more");
                return;
            }
            if (gui != _gui)
            {
                if (_gui != 0)
                {
                    EndGui("another reward screen replaced it");
                    ClearHandsOff("the screen it belonged to was replaced");
                }
                BeginGui(gui, sq);
            }
            if (!ReadSnap(gui, out var s))
            {
                if (!_readFailLogged) { _readFailLogged = true; Write($"could not read the reward screen 0x{gui:X}; nothing is done while this lasts"); }
                return;
            }
            _readFailLogged = false;

            // save-data values: log every change (this is where the grants show)
            var ud = ReadUd();
            if (ud.Ok && _udLast.Ok && (ud.Zenny != _udLast.Zenny || ud.Points != _udLast.Points || ud.Hr != _udLast.Hr || ud.Mr != _udLast.Mr))
                Write($"SAVE DATA changed in state 0x{s.State:X2} sub {s.Sub}: {UdChange(_udLast, ud)}");
            if (ud.Ok) _udLast = ud;
            if (!_udStart.Ok && ud.Ok) _udStart = ud;

            // the item list window: log every change of its phase or open request (evidence for the busy test)
            int busy = ListBusy(out var listInfo, out var listKey);
            _lastListInfo = listInfo;
            if (listKey != _lastListKey) { Write($"LIST WINDOW {listInfo} -> {(busy == 1 ? "busy" : busy == 0 ? "closed" : "unknown")}"); _lastListKey = listKey; }

            // the GUI phase (0 closed, 1 opening, 2 open, 3 closing): every change, for the time state 0 takes
            if (s.Phase != _lastPhase)
            {
                if (_lastPhase >= 0 || s.Phase != 0)
                    Write($"GUI phase {(_lastPhase < 0 ? "(none)" : _lastPhase.ToString())} -> {s.Phase} in state {St(s.State)} sub {s.Sub} " +
                          $"({_nowMs - _guiSinceMs} ms after the screen was found)");
                _lastPhase = s.Phase;
            }

            if (s.State != _lastState)
            {
                long frames = _frame - _stateSince, ms = _nowMs - _stateSinceMs;
                Write($"STATE {St(_lastState)} -> 0x{s.State:X2} sub {s.Sub} (after {frames} frames, {ms} ms) | {SnapText(s)}");
                if (_lastState >= 0) _stateTimes.Append($" {St(_lastState)} {frames} frames {ms} ms;");
                OnStateEnter(gui, s);
                _lastState = s.State;
                _lastSub = s.Sub;
                _stateSince = _frame;
                _stateSinceMs = _nowMs;
                _stable = 0;
                _animOk = 0;
                if (s.State >= 0xC && s.State <= 0x2D) Write($"  screen 0x{s.State:X2} at entry: {ScreenText(gui, s)}");
            }
            else
            {
                _stable++;
                if (s.Sub != _lastSub)
                {
                    if (s.State == 8 || s.State >= 0xB)
                        Write($"sub-state {_lastSub} -> {s.Sub} in state 0x{s.State:X2} ({_frame - _stateSince} frames, {_nowMs - _stateSinceMs} ms after the state began)" +
                              (s.State >= 0xC && s.State <= 0x2D ? " | " + ScreenText(gui, s) : ""));
                    _lastSub = s.Sub;
                    _animOk = 0;
                }
            }
            if (s.State == 0x3A) LogSaveJob(gui);
            if (_firstSnap) { _firstSnap = false; FirstSeen(s); }
            SampleAnim(gui, s);
            _last = s;

            if (_stopped) return;
            Act(gui, s, busy, listInfo);
        }

        // The first state seen on a reward screen. A normal screen is first seen in state 0 (the log line below shows
        // it). 2 or later: the plugin joined in the middle (loaded, reloaded, switched back on, or OnUpdate was not
        // called for a while); what was done before on this screen is not known.
        private void FirstSeen(Snap s)
        {
            _firstState = s.State;
            if (s.State < 2)
            {
                Write($"FIRST SEEN in state 0x{s.State:X2} sub {s.Sub} (normal start)");
                return;
            }
            _midScreen = true;
            _actedThisState = true;
            if (s.State >= 8) _did8 = true;
            Write($"FIRST SEEN in state 0x{s.State:X2} sub {s.Sub}: joined this reward screen in the middle; its item pages (2/5/9) are left " +
                  $"to the player, and the one-time action of this state{(s.State == 8 ? " (the appraisal)" : "")} is not done; the hold timer " +
                  "and the later states are handled as usual");
        }

        private void SampleAnim(long gui, Snap s)
        {
            bool page = s.State == 2 || s.State == 5 || s.State == 9 || (s.State == 8 && s.Sub == 0);
            if (!page) { _animOk = 0; _animInfo = null; return; }
            if (AnimDone(gui, out _animInfo) == 1) { if (_animOk++ == 0) _animOkSinceMs = _nowMs; }
            else _animOk = 0;
        }

        private void BeginGui(long gui, long sq)
        {
            _gui = gui;
            _guiSince = _frame;
            _lastState = -1; _lastSub = -1; _stateSince = _frame; _stable = 0;
            _stopped = false; _did8 = false; _actedThisState = false; _timerWrites = 0;
            _nextCheckFrame = 0; _lastCheckMsg = null; _lastBlockMsg = null; _lastNoteMsg = null; _toldLeft.Clear();
            _actions = 0; _last = default; _lastListInfo = null; _lastListKey = null;
            _stateSinceMs = _nowMs; _animOk = 0; _animInfo = null;
            _firstSnap = true; _firstState = -1; _midScreen = false; _leftPage = -1;
            _guiSinceMs = _nowMs; _lastPhase = -1; _stepWrites = 0; _stepWritesAll = 0; _timerLogged = 0; _lastJobSub = int.MinValue;
            _stateTimes.Clear();
            R(sq + 0x38, out int qphase);
            R(sq + 0x4C, out int qid);
            R(sq + 0x58, out int kind);
            _qid = qid;
            _udStart = ReadUd();
            _udLast = _udStart;
            Write($"REWARD SCREEN found: gui=0x{gui:X} quest={qid} sQuest phase={qphase} end kind={kind} thread={GetCurrentThreadId()}; " +
                  $"save data at start: {UdText(_udStart)}; settings: SendAllToBox={_config.SendAllToBox} SellOverflow={_config.SellOverflow}{(_sellOk ? "" : " (sell code differs: off)")} SkipMoneyScreens={_config.SkipMoneyScreens} " +
                  $"SkipContribution={_config.SkipContribution} FastForwardGauges={_config.FastForwardGauges}{(_gaugeOk ? "" : " (gauge code differs: off)")} " +
                  $"StableFrames={_config.StableFrames} StableMs={_config.StableMs}");
            RestoreHandsOff();
        }

        private void EndGui(string reason)
        {
            StateSummary();
            if (_lastState >= 0) _stateTimes.Append($" {St(_lastState)} {_frame - _stateSince} frames {_nowMs - _stateSinceMs} ms (until the end);");
            var now = ReadUd();
            Write($"REWARD SCREEN ended ({reason}) after {_frame - _guiSince} frames, {_nowMs - _guiSinceMs} ms; first state seen {St(_firstState)}; " +
                  $"last state {St(_lastState)}; actions {_actions}; gauge fill step writes {_stepWritesAll}" +
                  (_midScreen ? "; joined in the middle, item pages were left to the player" : "") +
                  (_stopped ? "; automation had been STOPPED for this screen" : ""));
            Write($"  time per state:{_stateTimes}");
            Write($"  amounts shown by the screen: zenny {_last.Zenny}, research points {_last.Points}, HR points {_last.Hr}, MR points {_last.Mr}");
            if (_udStart.Ok && now.Ok)
            {
                int dz = now.Zenny - _udStart.Zenny, dp = now.Points - _udStart.Points, dh = now.Hr - _udStart.Hr, dm = now.Mr - _udStart.Mr;
                string mrNote = dm != _last.Mr && _last.Mr > 0 && dm == (int)((uint)_last.Mr * 0x50u / 100u)
                    ? "80% of the screen: the game adds MR points at 80% in some cases"
                    : Same(dm, _last.Mr);
                Write($"  save data: start {UdText(_udStart)} -> now {UdText(now)}; change zenny {dz:+#;-#;0} ({Same(dz, _last.Zenny)}), " +
                      $"research points {dp:+#;-#;0} ({Same(dp, _last.Points)}), HR points {dh:+#;-#;0} ({Same(dh, _last.Hr)}), MR points {dm:+#;-#;0} ({mrNote})");
            }
            else Write($"  save data: start {UdText(_udStart)} -> now {UdText(now)}");
            _gui = 0;
            _lastState = -1;
            _firstSnap = false;
        }

        // ---------- hands-off record (process-wide; survives a reload of this plugin) ----------
        // SharpPluginLoader loads every (re)load into a new collectible load context, so static fields start over. AppDomain
        // data belongs to the process; only a string is stored, so nothing of this plugin's load context is kept alive.
        private static string GetHandsOff()
        {
            try { return AppDomain.CurrentDomain.GetData(HandsOffKey) as string; } catch { return null; }
        }

        private static void SetHandsOff(string value)
        {
            try { AppDomain.CurrentDomain.SetData(HandsOffKey, value); } catch { }
        }

        private string HandsOffPrefix() => $"{_gui:X}|{_qid}|";

        // level: "stopped", or "page N" (N = the state of an item page left to the player)
        private void SaveHandsOff(string level)
        {
            if (_gui == 0) return;
            string rec = HandsOffPrefix() + level;
            string cur = GetHandsOff();
            if (cur == rec || cur == HandsOffPrefix() + "stopped") return;
            SetHandsOff(rec);
            _mayHaveRecord = true;
            Write($"  hands-off record saved ({rec}); it is kept if the plugin is reloaded while this screen is open");
        }

        private void RestoreHandsOff()
        {
            string rec = GetHandsOff();
            if (rec == null) return;
            _mayHaveRecord = true;
            if (!rec.StartsWith(HandsOffPrefix(), StringComparison.Ordinal))
            {
                ClearHandsOff("it belonged to another screen or quest");
                return;
            }
            string level = rec.Substring(HandsOffPrefix().Length);
            if (level == "stopped")
            {
                _stopped = true;
                Write($"HANDS-OFF RECORD for this screen ({rec}): automation was STOPPED on it before; nothing is done on this screen");
            }
            else if (level.StartsWith("page ", StringComparison.Ordinal) && int.TryParse(level.Substring(5), out int page))
            {
                _leftPage = page;
                Write($"HANDS-OFF RECORD for this screen ({rec}): the item page 0x{page:X2} was left to the player before; it stays with the player");
            }
            else ClearHandsOff("it could not be understood");
        }

        private void ClearHandsOff(string why)
        {
            _mayHaveRecord = false;
            string rec = GetHandsOff();
            if (rec == null) return;
            SetHandsOff(null);
            Write($"hands-off record cleared ({why}): {rec}");
        }

        private static string St(int state) => state < 0 ? "(none)" : $"0x{state:X2}";

        private static string Same(int change, int shown) =>
            change == shown ? "same as the screen" : "differs from the screen; selling, a cap or other sources can explain it";

        private void StateSummary()
        {
            if (_timerWrites > 0) Write($"  hold timer was set to 0 {_timerWrites} times in state {St(_lastState)}");
            if (_stepWrites > 0) Write($"  gauge fill step was written {_stepWrites} times in state {St(_lastState)}");
        }

        private void OnStateEnter(long gui, Snap s)
        {
            StateSummary();
            _timerWrites = 0;
            _stepWrites = 0;
            _timerLogged = 0;
            _lastJobSub = int.MinValue;
            _actedThisState = false;
            _nextCheckFrame = 0;
            _pageAsked = false;
            _msgPrev = YesNoQueued(); // already open when the page was entered: not counted as the player's
            _lastCheckMsg = null;
            _lastBlockMsg = null;
            _lastNoteMsg = null;
            _toldLeft.Clear();
            if (s.State == 2 || s.State == 5 || s.State == 9)
            {
                ListOf(s.State, out int off, out int count, out _, out _);
                var e = ReadList(gui + off, count);
                if (e == null) Write($"  list {ListName(s.State)}: could not be read");
                else Write($"  list {ListName(s.State)}: {e.Count} entries, {e.Sum(x => (long)x.Count)} items: {EntriesText(e)}");
            }
        }

        // ---------- actions ----------
        private enum Want { None, SendAll, SellRest, Decide, Appraisal, Next }

        private Want Wanted(Snap s)
        {
            int st = s.State;
            if (st == 2 || st == 5 || st == 9)
            {
                if (!_config.SendAllToBox) return Want.None;
                if (_midScreen)
                {
                    TellLeft(Note($"state 0x{st:X2}: this reward screen was first seen in state 0x{_firstState:X2} (joined in the middle), item pages are left to the player"));
                    return Want.None;
                }
                if (st == _leftPage)
                {
                    TellLeft(Note($"state 0x{st:X2}: this page was left to the player before the plugin was reloaded (hands-off record)"));
                    return Want.None;
                }
                if (s.Offered == 0 && SellOn)
                    return _frame >= _nextCheckFrame ? Want.SellRest : Want.None;
                if (s.Offered == 0)
                {
                    TellLeft(Note($"state 0x{st:X2}: the game does not offer send-all (+0x21AF8 = 0: nothing left fits the box), page left to the player"));
                    return Want.None;
                }
                return _frame >= _nextCheckFrame ? Want.SendAll : Want.None;
            }
            if (st == 3 || st == 6 || st == 10) return _actedThisState ? Want.None : Want.Decide;
            if (st == 8) return s.Sub == 0 && !_did8 ? Want.Appraisal : Want.None;
            // 0xC-0x2D: see ActScreens
            if (st == 0x2E) return _config.SkipMoneyScreens && !_actedThisState ? Want.Next : Want.None;
            if (st == 0x33) return _config.SkipContribution && !_actedThisState ? Want.Next : Want.None;
            return Want.None;
        }

        private void Act(long gui, Snap s, int listBusy, string listInfo)
        {
            if (s.State >= 0xC && s.State <= 0x2D) { ActScreens(gui, s); return; }
            if (SellOn && (s.State == 2 || s.State == 5 || s.State == 9))
            {
                // a Yes/No or message that appears after the page was entered (the player's own sell prompt, also
                // answered "No"): nothing is sold on this page
                bool q = YesNoQueued();
                if (q && !_msgPrev && !_pageAsked) { _pageAsked = true; Write($"NOTE state 0x{s.State:X2}: a Yes/No or message opened on this page; SellOverflow sells nothing here"); }
                _msgPrev = q;
            }
            var want = Wanted(s);
            if (want == Want.SellRest && _pageAsked)
            {
                // the player opened the sell prompt (or another Yes/No) on this page: the page is theirs, also after "No"
                LeavePage(s, $"state 0x{s.State:X2} {ListName(s.State)}: a Yes/No or message was opened on this page (the player's own sell prompt?), nothing is sold; page left to the player");
                return;
            }
            if (want == Want.None || _stable < _config.StableFrames || _nowMs - _stateSinceMs < _config.StableMs) return;

            string block = null, detail = null;
            if (s.Hidden != 0) block = "the screen is hidden (+0x28FC)";
            else if (s.Phase != 2) block = $"the screen is not open (phase {s.Phase})";
            else if (!HasFocus(s)) block = $"the screen does not have the input focus (22C1={s.In1} 22C2={s.In2} 229C=0x{s.F229C:X})";
            else if ((want == Want.SendAll || want == Want.SellRest || want == Want.Appraisal) && !AnimSettled())
            {
                block = _animOk > 0 ? "the page animation has just finished (the game's animation-finished test), waiting StableFrames / StableMs"
                      : _animInfo == null ? "the page animation cannot be read; the game's animation-finished test is not known to be true"
                      : "the page animation is still playing (the game's animation-finished test is false; the game ignores decide now)";
                detail = _animInfo;
            }
            else if (listBusy == 1) block = $"the item list window is open, opening or closing ({listInfo})";
            else if (listBusy != 0 && s.State >= 2 && s.State <= 10)
            {
                block = $"the item list window cannot be checked ({listInfo}), item pages left to the player";
                TellLeft($"state 0x{s.State:X2}: the item list window was not found yet or cannot be read; waiting (nothing is done on this page until it can be checked)");
            }
            else if (s.State >= 2 && s.State <= 10) block = QueueBlock(out detail);
            if (block != null)
            {
                if (block != _lastBlockMsg)
                {
                    Write($"WAIT in state 0x{s.State:X2} sub {s.Sub} ({want}): {block}{(detail != null ? " [" + detail + "]" : "")}");
                    _lastBlockMsg = block;
                }
                return;
            }
            _lastBlockMsg = null;

            switch (want)
            {
                case Want.SendAll: SendAll(gui, s); break;
                case Want.SellRest: SellRest(gui, s); break;
                case Want.Decide: Decide(gui, s, false); break;
                case Want.Appraisal: Decide(gui, s, true); break;
                case Want.Next: Next(gui, s); break;
            }
        }

        // 0xC-0x2D: two plain writes, both what the game's own code reaches anyway, so no StableFrames / StableMs wait and
        // both may happen in the same frame (the "one action per frame" rule is for the calls on the pages 2-10, 0x2E and
        // 0x33). Still only while the screen is shown, open and has the input focus.
        private void ActScreens(long gui, Snap s)
        {
            GaugePlan plan = default;
            // Only in sub-state 4: one OnUpdate falls between the game's call that moves 3 -> 4 (or 5 -> 4 after a rank-up)
            // and its first sub-state-4 call (if a call is missed, one fill step runs at the game's own size, nothing
            // else). In sub-state 3 the shown points may not be set yet, so the plugin does not write there.
            bool gauge = _gaugeOk && _config.FastForwardGauges && (s.State == 0x10 || s.State == 0x11) && s.Sub == 4
                         && GaugeNeeded(gui, s, out plan);
            bool timer = _config.SkipMoneyScreens && s.Limit != 0f;
            if (!gauge && !timer) return;
            string block = null;
            if (s.Hidden != 0) block = "the screen is hidden (+0x28FC)";
            else if (s.Phase != 2) block = $"the screen is not open (phase {s.Phase})";
            else if (!HasFocus(s)) block = $"the screen does not have the input focus (22C1={s.In1} 22C2={s.In2} 229C=0x{s.F229C:X})";
            if (block != null)
            {
                string what = gauge && timer ? "gauge step, timer" : gauge ? "gauge step" : "timer";
                if (block != _lastBlockMsg)
                {
                    Write($"WAIT in state 0x{s.State:X2} sub {s.Sub} ({what}): {block}");
                    _lastBlockMsg = block;
                }
                return;
            }
            _lastBlockMsg = null;
            if (gauge) GaugeStep(gui, s, plan);
            if (timer) ZeroTimer(gui, s);
        }

        // ---------- HR / MR gauge (0x10 / 0x11) ----------
        private struct GaugePlan
        {
            public bool Hr;
            public uint Shown, Target, Next, Start, Rank;
            public int Step;
            public byte Flag;
        }

        // The step that makes the game's next sub-state-4 call reach the save-data value: target - shown. Nothing to do when
        // the shown points already reach the target, or when the step already has that value.
        private bool GaugeNeeded(long gui, Snap s, out GaugePlan p)
        {
            p = default;
            p.Hr = s.State == 0x10;
            long ud = Ud();
            if (ud == 0) return false;
            if (!R(gui + (p.Hr ? OffHrShown : OffMrShown), out p.Shown) || !R(ud + (p.Hr ? 0x9C : 0xD8), out p.Target) || !R(gui + OffStep, out p.Step))
                return false;
            R(gui + (p.Hr ? OffHrNext : OffMrNext), out p.Next);
            R(gui + (p.Hr ? OffHrStart : OffMrStart), out p.Start);
            R(gui + (p.Hr ? OffHrRank : OffMrRank), out p.Rank);
            R(gui + (p.Hr ? OffHrFlag : OffMrFlag), out p.Flag);
            if (p.Target <= p.Shown) return false;
            if (p.Target > 99_999_999)
            {
                Note($"state 0x{s.State:X2}: the save data has {p.Target} {(p.Hr ? "HR" : "MR")} points, above the game's cap 99,999,999; the gauge is left to the game");
                return false;
            }
            return p.Step != (int)(p.Target - p.Shown);
        }

        private void GaugeStep(long gui, Snap s, GaugePlan p)
        {
            int step = (int)(p.Target - p.Shown);
            string name = p.Hr ? "HR" : "MR";
            if (!WriteInt(gui + OffStep, step))
            {
                Note($"state 0x{s.State:X2}: could not write the gauge fill step");
                return;
            }
            R(gui + OffStep, out int back);
            _actions++;
            _stepWrites++;
            _stepWritesAll++;
            uint reach = p.Next != 0 && p.Target >= p.Next ? p.Next : p.Target;
            Write($"ACTION {name} gauge fill step +0x17600 {p.Step} -> {step} (read back {back}) in state 0x{s.State:X2} sub {s.Sub}: " +
                  $"points shown {p.Shown}, save data {name} points {p.Target} (ud+0x{(p.Hr ? 0x9C : 0xD8):X}), this level {p.Start}-{p.Next}, " +
                  $"rank shown {p.Rank}, rank-up flag {p.Flag}; the game's next fill call goes to {reach}" +
                  (reach == p.Next && p.Target >= p.Next ? " and plays the rank-up (sub-state 5)" : ""));
        }

        // From OnUpdate this is only a focus test (+0x22C1 or +0x22C2 set: this GUI has the input focus; bit 10 of +0x229C
        // clear), not an input lock. The page animation lock is checked separately (AnimDone).
        private static bool HasFocus(Snap s) => ((s.F229C >> 10) & 1) == 0 && (s.In1 != 0 || s.In2 != 0);

        private bool AnimSettled() => _animOk >= _config.StableFrames && _nowMs - _animOkSinceMs >= _config.StableMs;

        // The game's "current GUI animation finished" test (FnAnimDoneRva, with gui and 0) done with own reads; its code
        // and the getter's are checked at load. 1 finished, 0 still playing, -1 cannot be read (treated as not finished).
        private static int AnimDone(long gui, out string info)
        {
            info = null;
            if (!R(gui + 0x370, out byte f370)) return -1;
            if ((f370 & 1) == 0) { info = "no animation control (+0x370 bit 0 clear)"; return 1; }
            if (!R(gui + 0x2E0, out long a)) return -1;
            if (a == 0) { info = "no current animation (+0x2E0 = 0)"; return 1; }
            if (!R(a + 4, out int playState)) return -1;
            if (playState != 2) { info = $"current animation state {playState} (not 2)"; return 1; }
            if (!R(a + 0x18, out uint idx) || !R(gui + 0x2D4, out float cur) || !R(gui + 0x2B0, out long table)) return -1;
            if (!R(table + idx * 24L + 0x10, out long e) || !R(e + 4, out uint len)) return -1;
            bool playing = (float)len > cur || (len == 0 && (cur == 0f || float.IsNaN(cur)));
            info = $"animation {idx} frame {cur:0.##} of {len}";
            return playing ? 0 : 1;
        }

        // Queued or open GUI requests that a send-all / decide on the pages 2-10 must not run past. Null when none.
        private string QueueBlock(out string detail)
        {
            detail = null;
            long g = P(_exe + SMhGuiRva);
            if (!Plausible(g) || !R(g + GuiReqCount, out long q) || !R(g + GuiMsgReqCount, out long qm) || !R(g + GuiMsgBusy, out byte msg))
                return "the GUI request queues (sMhGUI+0xBD68 / +0x8F60 / +0x146C0) cannot be read";
            if (q != 0) return $"{q} GUI request(s) pending (sMhGUI+0xBD68)";
            if (qm != 0) return $"{qm} Yes/No or message request(s) queued (sMhGUI+0x8F60), e.g. the sell confirmation";
            if (msg != 0)
            {
                detail = MsgWindowText(g);
                return "a message or Yes/No window is queued or open (sMhGUI+0x146C0)";
            }
            return null;
        }

        // a Yes/No or message request queued, or a message window queued or open
        private bool YesNoQueued()
        {
            long g = P(_exe + SMhGuiRva);
            return Plausible(g) && ((R(g + GuiMsgReqCount, out long qm) && qm != 0) || (R(g + GuiMsgBusy, out byte msg) && msg != 0));
        }

        private static string MsgWindowText(long g)
        {
            long w = P(g + GuiMsgWindow);
            if (!Plausible(w)) return "message window sMhGUI+0x13D60 not found";
            string f = R(w + 0x2298, out uint fl) ? $"0x{fl:X}" : "?";
            string c = R(w + 0x2C38, out long n) ? n.ToString() : "?";
            return $"message window 0x{w:X}: +0x2298 = {f}, queued messages (+0x2C38) = {c}";
        }

        private string QueueText()
        {
            long g = P(_exe + SMhGuiRva);
            string q = R(g + GuiReqCount, out long qn) ? qn.ToString() : "?";
            string qm = R(g + GuiMsgReqCount, out long qmn) ? qmn.ToString() : "?";
            string m = R(g + GuiMsgBusy, out byte mb) ? mb.ToString() : "?";
            return $"GUI requests {q} Yes/No requests {qm} message window busy {m}";
        }

        private void Decide(long gui, Snap s, bool appraisal)
        {
            if (appraisal) _did8 = true; else _actedThisState = true;
            _actions++;
            _fnDecide((nint)gui, 0u, 0ul);
            R(gui + OffState, out int st);
            R(gui + OffSub, out int sub);
            Write($"ACTION decide exe+0x{FnDecideRva:X}(gui, 0, 0) in state 0x{s.State:X2} sub {s.Sub}{(appraisal ? " (starts the appraisal)" : "")} -> now state 0x{st:X2} sub {sub}");
        }

        private void Next(long gui, Snap s)
        {
            _actedThisState = true;
            _actions++;
            _fnNext((nint)gui);
            R(gui + OffState, out int st);
            R(gui + OffSub, out int sub);
            Write($"ACTION nextState exe+0x{FnNextRva:X}(gui) in state 0x{s.State:X2} sub {s.Sub} -> now state 0x{st:X2} sub {sub}");
        }

        private void ZeroTimer(long gui, Snap s)
        {
            if (!WriteFloat(gui + OffTimerLimit, 0f))
            {
                Note($"state 0x{s.State:X2}: could not write the hold timer limit");
                return;
            }
            _actions++;
            _timerWrites++;
            // every write is logged (the game sets the limit once per intro, so a state has one or a few); capped at 20
            // lines per state in case a screen sets it again and again
            if (_timerLogged < 20)
            {
                _timerLogged++;
                Write($"ACTION hold timer limit +0x16C84 {s.Limit:0.###} -> 0 in state 0x{s.State:X2} sub {s.Sub} (elapsed {s.Elapsed:0.###}; " +
                      $"{_frame - _stateSince} frames, {_nowMs - _stateSinceMs} ms after the state began); what decide does in the hold sub-state" +
                      (_timerLogged == 20 ? "; further writes in this state are only counted" : ""));
            }
        }

        // the gauge / widget fields of the screens 0xC-0x2D, for the log (read only)
        private string ScreenText(long gui, Snap s)
        {
            var sb = new StringBuilder();
            R(gui + OffStep, out int step);
            sb.Append($"timer {s.Elapsed:0.###}/{s.Limit:0.###}");
            if (s.State == 0xC) sb.Append($", zenny {s.Zenny}, zenny widget frame {WidgetFrame(gui + OffZennyW)}");
            else if (s.State == 0xD) sb.Append($", research points {s.Points}, widget frame {WidgetFrame(gui + OffPointsW)}");
            else if (s.State == 0x10 || s.State == 0x11)
            {
                bool hr = s.State == 0x10;
                R(gui + (hr ? OffHrShown : OffMrShown), out uint shown);
                R(gui + (hr ? OffHrRank : OffMrRank), out uint rank);
                R(gui + (hr ? OffHrStart : OffMrStart), out uint start);
                R(gui + (hr ? OffHrNext : OffMrNext), out uint next);
                R(gui + (hr ? OffHrFlag : OffMrFlag), out byte flag);
                long ud = Ud();
                string target = ud != 0 && R(ud + (hr ? 0x9C : 0xD8), out uint t) ? t.ToString() : "?";
                sb.Append($", step {step}, {(hr ? "HR" : "MR")} points shown {shown} of {target} (save data), level {start}-{next}, rank shown {rank}, " +
                          $"rank-up flag {flag}, panel frame {WidgetFrame(gui + (hr ? OffHrPanel : OffMrPanel))}");
            }
            else sb.Append($", step {step}");
            return sb.ToString();
        }

        private static string WidgetFrame(long slot)
        {
            long w = P(slot);
            return Plausible(w) && R(w + OffWidgetFrame, out float f) ? f.ToString("0.##") : "?";
        }

        // 0x3A: the autosave job, only read: every change of its sub-state, with the minimum time it still
        // waits and the save status of sUserData (+0x1F8D0 status, +0x1F8D4 result)
        private void LogSaveJob(long gui)
        {
            if (!R(gui + OffJobSub, out int sub) || sub == _lastJobSub) return;
            R(gui + OffJobKind, out int kind);
            R(gui + OffJobTimeout, out float timeout);
            R(gui + OffJobMin, out float min);
            long u = P(_exe + SUserDataRva);
            string st = Plausible(u) && R(u + 0x1F8D0, out int status) && R(u + 0x1F8D4, out int result) ? $"status {status} result {result}" : "status ?";
            Write($"save job sub-state {(_lastJobSub == int.MinValue ? "(none)" : _lastJobSub.ToString())} -> {sub} in state 0x3A " +
                  $"({_frame - _stateSince} frames, {_nowMs - _stateSinceMs} ms after the state began) | kind {kind}, timeout {timeout:0.###}, " +
                  $"minimum time left {min:0.###} s | save data {st}");
            _lastJobSub = sub;
        }

        private string Note(string msg)
        {
            if (msg == _lastNoteMsg) return msg;
            _lastNoteMsg = msg;
            Write("NOTE " + msg);
            return msg;
        }

        // A page left to the player: one line in the SharpPluginLoader log per page visit and reason (also with WriteLog
        // off), so a player can see why a page stayed on screen.
        private readonly HashSet<string> _toldLeft = new();
        private void TellLeft(string msg)
        {
            if (!_toldLeft.Add(msg)) return;
            try { Log.Info("[QuestEndAuto] " + msg); } catch { }
        }

        // ---------- send-all ----------
        private static string ListName(int state) => state == 2 ? "L1 (items)" : state == 5 ? "L2 (Palico)" : "L3 (appraisal)";

        private static void ListOf(int state, out int off, out int count, out int gridOff, out int type)
        {
            if (state == 2) { off = OffL1; count = 1000; gridOff = OffGrid1; type = 0; }
            else if (state == 5) { off = OffL2; count = 40; gridOff = OffGrid2; type = 1; }
            else { off = OffL3; count = 1000; gridOff = OffGrid3; type = 2; }
        }

        private static List<Entry> ReadList(long list, int count)
        {
            var res = new List<Entry>();
            var buf = new byte[count * EntrySize];
            if (!ReadBytes(list, buf, buf.Length)) return null;
            for (int i = 0; i < count; i++)
            {
                uint id = BitConverter.ToUInt32(buf, i * EntrySize + 0x10);
                if (id == 0) continue;
                res.Add(new Entry { Index = i, Id = id, Count = BitConverter.ToInt32(buf, i * EntrySize + 0x14) });
            }
            return res;
        }

        private static string EntriesText(List<Entry> e)
        {
            if (e == null) return "(could not read)";
            if (e.Count == 0) return "(empty)";
            return string.Join(", ", e.Select(x => $"#{x.Index} id {x.Id} x{x.Count}"));
        }

        private static bool BoxCat(int cat, out int baseOff, out int slots)
        {
            switch (cat)
            {
                case 0: baseOff = 0x38A08; slots = 200; return true;
                case 1: baseOff = 0x39688; slots = 200; return true;
                case 2: baseOff = 0x3A308; slots = 1250; return true;
                case 6: baseOff = 0x3F128; slots = 500; return true;
                default: baseOff = 0; slots = 0; return false;
            }
        }

        // id -> (category, total count in the box) for the given ids, read from the box itself
        private Dictionary<uint, (int cat, long have)> BoxCounts(IEnumerable<uint> ids, Dictionary<uint, int> cats)
        {
            var res = new Dictionary<uint, (int, long)>();
            long ud = Ud();
            if (ud == 0) return res;
            var boxes = new Dictionary<int, byte[]>();
            foreach (var id in ids)
            {
                if (!cats.TryGetValue(id, out int cat) || !BoxCat(cat, out int baseOff, out int slots)) continue;
                if (!boxes.TryGetValue(cat, out var box))
                {
                    box = new byte[slots * 0x10];
                    if (!ReadBytes(ud + baseOff, box, box.Length)) continue;
                    boxes[cat] = box;
                }
                long have = 0;
                for (int i = 0; i < box.Length / 0x10; i++)
                    if (BitConverter.ToUInt32(box, i * 0x10 + 8) == id) have += BitConverter.ToInt32(box, i * 0x10 + 0xC);
                res[id] = (cat, have);
            }
            return res;
        }

        // The strict check: every remaining entry fits into the item box. True only when it is proven.
        private bool BoxCheck(List<Entry> entries, out string report, out Dictionary<uint, int> cats)
        {
            cats = new Dictionary<uint, int>();
            var sums = new Dictionary<uint, long>();
            foreach (var e in entries)
            {
                if (e.Id == 0xFFFFFFFF || e.Count <= 0 || e.Count > 9999) { report = $"entry #{e.Index} has id {e.Id} count {e.Count}"; return false; }
                sums[e.Id] = (sums.TryGetValue(e.Id, out var v) ? v : 0) + e.Count;
            }
            long ud = Ud();
            if (ud == 0) { report = "the save data (sUserData) cannot be read"; return false; }
            var boxes = new Dictionary<int, byte[]>();
            var empty = new Dictionary<int, int>();
            var needNew = new Dictionary<int, int>();
            var sb = new StringBuilder();
            foreach (var (id, need) in sums)
            {
                int cat = _fnCategory(unchecked((int)id));
                cats[id] = cat;
                if (!BoxCat(cat, out int baseOff, out int slots)) { report = $"id {id}: category {cat} has no item box slots"; return false; }
                if (!boxes.TryGetValue(cat, out var box))
                {
                    box = new byte[slots * 0x10];
                    if (!ReadBytes(ud + baseOff, box, box.Length)) { report = $"the item box category {cat} cannot be read"; return false; }
                    boxes[cat] = box;
                    int n = 0;
                    for (int i = 0; i < slots; i++) if (BitConverter.ToUInt32(box, i * 0x10 + 8) == 0) n++;
                    empty[cat] = n;
                }
                int first = -1, existing = 0;
                for (int i = 0; i < slots; i++)
                {
                    if (BitConverter.ToUInt32(box, i * 0x10 + 8) != id) continue;
                    first = i;
                    existing = BitConverter.ToInt32(box, i * 0x10 + 0xC);
                    break;
                }
                uint gameRoom = unchecked((uint)_fnCapacity(unchecked((int)id), 1));
                if (first >= 0)
                {
                    long room = Math.Min(Math.Max(0L, 9999L - existing), gameRoom);
                    if (need > room) { report = $"id {id}: {need} to send, room for {room} (box stack {existing}, game says {gameRoom})"; return false; }
                    sb.Append($" id {id}: {need} onto stack {existing} (room {room});");
                }
                else
                {
                    if (gameRoom != 9999 || need > 9999) { report = $"id {id}: {need} to send, not in the box, game says room {gameRoom}"; return false; }
                    needNew[cat] = (needNew.TryGetValue(cat, out var k) ? k : 0) + 1;
                    sb.Append($" id {id}: {need} into a new slot (category {cat});");
                }
            }
            foreach (var (cat, n) in needNew)
            {
                if (n > empty[cat]) { report = $"category {cat}: {n} new kinds but only {empty[cat]} empty slots"; return false; }
                sb.Append($" category {cat}: {n} new kinds, {empty[cat]} empty slots;");
            }
            report = sb.ToString().Trim();
            return true;
        }

        private void SendAll(long gui, Snap s)
        {
            ListOf(s.State, out int off, out int count, out int gridOff, out int type);
            string name = ListName(s.State);
            long list = gui + off;
            long grid = P(gui + gridOff);
            uint cells = 0;
            if (!Plausible(grid) || !R(grid + 0x1D8, out cells) || cells == 0 || cells > 1000 || (type == 1 ? cells < 40 : cells < (uint)Math.Max(1, s.PerPage)))
            {
                LeavePage(s, $"state 0x{s.State:X2} {name}: the page grid looks wrong (grid 0x{grid:X}, cells {cells}, per page {s.PerPage}); page left to the player");
                return;
            }
            var entries = ReadList(list, count);
            if (entries == null) { LeavePage(s, $"state 0x{s.State:X2} {name}: the list cannot be read; page left to the player"); return; }
            if (entries.Count == 0) { _nextCheckFrame = long.MaxValue; Check($"state 0x{s.State:X2} {name}: the list is already empty, nothing to send"); return; }

            if (!BoxCheck(entries, out var report, out var cats))
            {
                if (SellOn && _pageAsked)
                {
                    LeavePage(s, $"state 0x{s.State:X2} {name}: BOX CHECK FAILED ({report}) and a Yes/No or message was opened on this page; nothing is taken or sold, page left to the player");
                    return;
                }
                if (SellOn)
                {
                    TakeFittingThenSell(gui, s, list, count, grid, cells, type, name, entries, report);
                    return;
                }
                LeavePage(s, $"state 0x{s.State:X2} {name}: BOX CHECK FAILED, page left to the player: {report}");
                return;
            }

            var ids = entries.Select(e => e.Id).Distinct().ToList();
            var before = BoxCounts(ids, cats);
            Write($"ACTION send-all {name} (type {type}, grid 0x{grid:X} with {cells} cells, page {s.Page + 1}/{s.Pages}): " +
                  $"{entries.Count} entries, {entries.Sum(e => (long)e.Count)} items: {EntriesText(entries)}");
            Write($"  box check passed:{(report.Length > 0 ? " " + report : "")}");

            // the same closure the game's list window keeps for its confirm (vtable SendAllCallableVtRva)
            nint clo = Marshal.AllocHGlobal(0x40);
            try
            {
                new Span<byte>((void*)clo, 0x40).Clear();
                *(long*)(clo + 0x00) = _exe + SendAllCallableVtRva;
                *(long*)(clo + 0x08) = list;
                *(uint*)(clo + 0x10) = (uint)count;
                *(long*)(clo + 0x18) = grid;
                *(uint*)(clo + 0x20) = (uint)type;
                *(long*)(clo + 0x28) = gui;
                uint* u = stackalloc uint[2];
                int* answer = stackalloc int[2];
                u[0] = 0; u[1] = 0; answer[0] = 0; answer[1] = 0; // 0 = confirm
                _actions++;
                _fnSendAll(clo, (nint)u, (nint)answer);
            }
            finally { Marshal.FreeHGlobal(clo); }

            var left = ReadList(list, count);
            R(gui + OffState, out int st);
            R(gui + OffSub, out int sub);
            R(gui + OffOffered, out byte offered);
            var after = BoxCounts(ids, cats);
            var moved = new StringBuilder();
            foreach (var id in ids)
            {
                long sent = entries.Where(e => e.Id == id).Sum(e => (long)e.Count);
                bool hb = before.TryGetValue(id, out var b), ha = after.TryGetValue(id, out var a);
                string d = hb && ha ? $"{b.have} -> {a.have} ({(a.have - b.have == sent ? "+" + sent + ", all arrived" : $"{a.have - b.have:+#;-#;0}, list had {sent}: not all in the box (some kinds go to other storage)")})" : "box not readable";
                moved.Append($" id {id}: {d};");
            }
            Write($"  after send-all: state 0x{st:X2} sub {sub}, +0x21AF8={offered}, entries left {(left == null ? "(could not read)" : left.Count.ToString())}");
            Write($"  item box:{moved}");
            if (left == null || left.Count > 0)
            {
                _stopped = true;
                Write($"STOPPED: the list {name} is not empty after send-all ({EntriesText(left)}); nothing more is done on this reward screen. " +
                      "If the state moved on, those entries may be lost; please keep this log.");
                SaveHandsOff("stopped");
                try { Log.Warn($"[QuestEndAuto] STOPPED: the list {name} is not empty after send-all; nothing more is done on this reward screen"); } catch { }
            }
        }

        // ---------- SellOverflow (1.1.0) ----------
        private bool SellOn => _sellOk && _config.SellOverflow;
        private bool _pageAsked, _msgPrev;  // a Yes/No or message appeared on this item page after it was entered

        // The entries left may be sold: each a normal item, no room in the box by the game's own count (the same test the
        // game's after-take routine uses), a price above 0, the total below 2^31. True only when all of that holds.
        private bool SellPlan(List<Entry> entries, out long total, out string report)
        {
            total = 0;
            var sb = new StringBuilder();
            foreach (var e in entries)
            {
                if (e.Id == 0xFFFFFFFF || e.Count <= 0 || e.Count > 9999) { report = $"entry #{e.Index} has id {e.Id} count {e.Count}"; return false; }
                int id = unchecked((int)e.Id);
                if ((_fnSpecial(id) & 0xFF) != 0) { report = $"entry #{e.Index} id {e.Id} is the special kind of item the game keeps elsewhere"; return false; }
                uint room = unchecked((uint)_fnCapacity(id, 1));
                if (room != 0) { report = $"entry #{e.Index} id {e.Id} x{e.Count}: the game says the box still has room {room}"; return false; }
                int price = _fnPrice(id);
                if (price <= 0) { report = $"entry #{e.Index} id {e.Id} x{e.Count}: sell price {price}"; return false; }
                total += (long)price * e.Count;
                sb.Append($" id {e.Id} x{e.Count} at {price};");
            }
            if (total > int.MaxValue) { report = $"the total {total} does not fit the game's 32-bit addition"; return false; }
            report = sb.ToString().Trim();
            return true;
        }

        // Sells every entry left in the list with the game's own sell confirm (answer 0 = Yes). The game adds the zenny
        // and moves to the next state. Afterwards the list must be empty, as after send-all.
        private void CallSell(long gui, Snap s, long list, int count, string name, List<Entry> entries, long total, string report)
        {
            long ud = Ud();
            int z0 = 0;
            bool z0ok = ud != 0 && R(ud + 0x94, out z0);
            Write($"ACTION sell {name} (page {s.Page + 1}/{s.Pages}): {entries.Count} entries, {entries.Sum(e => (long)e.Count)} items, " +
                  $"{total} zenny at the game's prices{(z0ok && z0 + total > 99999999 ? $" (zenny {z0}: the game stops at 99,999,999)" : "")}: {report}");
            nint clo = Marshal.AllocHGlobal(0x40);
            try
            {
                new Span<byte>((void*)clo, 0x40).Clear();
                *(long*)(clo + 0x00) = _exe + SellCallableVtRva;
                *(long*)(clo + 0x08) = list;
                *(uint*)(clo + 0x10) = (uint)count;
                *(long*)(clo + 0x18) = gui;
                uint* u = stackalloc uint[2];
                int* answer = stackalloc int[2];
                u[0] = 0; u[1] = 0; answer[0] = 0; answer[1] = 0; // 0 = Yes
                _actions++;
                _fnSell(clo, (nint)u, (nint)answer);
            }
            finally { Marshal.FreeHGlobal(clo); }

            var left = ReadList(list, count);
            R(gui + OffState, out int st);
            R(gui + OffSub, out int sub);
            int z1 = 0;
            bool z1ok = ud != 0 && R(ud + 0x94, out z1);
            Write($"  after sell: state 0x{st:X2} sub {sub}, entries left {(left == null ? "(could not read)" : left.Count.ToString())}, " +
                  $"zenny {(z0ok ? z0.ToString() : "?")} -> {(z1ok ? z1.ToString() : "?")}");
            try { Log.Info($"[QuestEndAuto] sold what did not fit the item box ({name}): {entries.Count} entries, {entries.Sum(e => (long)e.Count)} items, {total} zenny"); } catch { }
            if (left == null || left.Count > 0)
            {
                _stopped = true;
                Write($"STOPPED: the list {name} is not empty after selling ({EntriesText(left)}); nothing more is done on this reward screen. " +
                      "Please keep this log.");
                SaveHandsOff("stopped");
                try { Log.Warn($"[QuestEndAuto] STOPPED: the list {name} is not empty after selling; nothing more is done on this reward screen"); } catch { }
            }
        }

        // The game does not offer send-all (nothing left fits): sell the rest.
        private void SellRest(long gui, Snap s)
        {
            _nextCheckFrame = long.MaxValue; // once per page
            ListOf(s.State, out int off, out int count, out _, out _);
            string name = ListName(s.State);
            long list = gui + off;
            var entries = ReadList(list, count);
            if (entries == null) { LeavePage(s, $"state 0x{s.State:X2} {name}: the list cannot be read; page left to the player"); return; }
            if (entries.Count == 0) { Check($"state 0x{s.State:X2} {name}: send-all not offered and the list is empty, nothing to sell"); return; }
            if (!SellPlan(entries, out long total, out var report))
            {
                LeavePage(s, $"state 0x{s.State:X2} {name}: nothing fits the box, but NOT SOLD ({report}); page left to the player");
                return;
            }
            CallSell(gui, s, list, count, name, entries, total, report);
        }

        // Some entries fit and some do not: what the game's send-all does, without its message, then sell the rest.
        private void TakeFittingThenSell(long gui, Snap s, long list, int count, long grid, uint cells, int type, string name, List<Entry> entries, string boxReport)
        {
            _nextCheckFrame = long.MaxValue; // once per page
            foreach (var e in entries)
                if (e.Id == 0xFFFFFFFF || e.Count <= 0 || e.Count > 9999)
                {
                    LeavePage(s, $"state 0x{s.State:X2} {name}: not everything fits the box ({boxReport}) and entry #{e.Index} has id {e.Id} count {e.Count}; page left to the player");
                    return;
                }
            if (!R(gui + OffPerPage, out uint perPage) || !R(gui + OffPage, out uint page) || perPage == 0 || perPage > cells || (type == 1 && cells < (uint)count))
            {
                LeavePage(s, $"state 0x{s.State:X2} {name}: the page layout looks wrong (per page {perPage}, cells {cells}); page left to the player");
                return;
            }
            var ids = entries.Select(e => e.Id).Distinct().ToList();
            var cats = new Dictionary<uint, int>();
            foreach (var id in ids) cats[id] = _fnCategory(unchecked((int)id));
            var before = BoxCounts(ids, cats);
            Write($"ACTION take what fits {name} (type {type}, grid 0x{grid:X} with {cells} cells, page {s.Page + 1}/{s.Pages}): not everything fits ({boxReport}); " +
                  $"{entries.Count} entries, {entries.Sum(e => (long)e.Count)} items: {EntriesText(entries)}");
            // the same calls, in the same order and with the same arguments, as the game's send-all confirm
            _actions++;
            uint start = page * perPage;
            for (uint i = 0; i < (uint)count; i++)
            {
                uint cell = 0xFFFF;
                if (type == 1) cell = i;
                else if (start <= i && i < start + perPage) cell = i - start;
                _fnTakeOne((nint)gui, cell, i, (nint)list, (uint)count, (nint)grid, (uint)type);
            }
            ulong done = _fnAfterTake((nint)gui, (nint)list, (uint)count, (nint)grid, (uint)type, 0);

            var left = ReadList(list, count);
            var after = BoxCounts(ids, cats);
            var moved = new StringBuilder();
            foreach (var id in ids)
            {
                bool hb = before.TryGetValue(id, out var b), ha = after.TryGetValue(id, out var a);
                moved.Append(hb && ha ? $" id {id}: {b.have} -> {a.have};" : $" id {id}: box not readable;");
            }
            R(gui + OffOffered, out byte offered);
            Write($"  after taking: the game's after-take says {((done & 0xFF) != 0 ? "go on" : "what is left fits nowhere")}, +0x21AF8={offered}, " +
                  $"entries left {(left == null ? "(could not read)" : left.Count.ToString())}; item box:{moved}");
            if (left == null) { LeavePage(s, $"state 0x{s.State:X2} {name}: the list cannot be read after taking; page left to the player"); return; }
            if ((done & 0xFF) != 0)
            {
                if (left.Count > 0)
                {
                    // send-all would move on here with items still in the list; the plugin does not
                    LeavePage(s, $"state 0x{s.State:X2} {name}: after taking, the game would move on but {left.Count} entries are still in the list ({EntriesText(left)}); page left to the player");
                    return;
                }
                // the list is empty: send-all moves on here (nextState)
                _fnNext((nint)gui);
                R(gui + OffState, out int st);
                Write($"  nextState as send-all does: state 0x{st:X2}");
                return;
            }
            if (left.Count == 0) { Check($"state 0x{s.State:X2} {name}: the list is empty after taking"); return; }
            // what is left fits nowhere: sold on a later frame through SellRest, after every guard has passed again
            // (the after-take routine changes the page's button and may start turning the page)
            _nextCheckFrame = _frame + 1;
            _animOk = 0; // the page must settle again: StableFrames and StableMs of the game's animation-finished test
            Write($"  what is left fits nowhere ({left.Count} entries): sold on a later frame, once the page has settled");
        }

        // The page stays with the player for this state entry, and also after a reload of the plugin on this screen.
        private void LeavePage(Snap s, string msg)
        {
            _nextCheckFrame = long.MaxValue;
            TellLeft(msg);
            Check(msg);
            SaveHandsOff($"page {s.State}");
        }

        private void Check(string msg)
        {
            if (msg == _lastCheckMsg) return;
            _lastCheckMsg = msg;
            Write(msg);
        }

        // ---------- the item list window (uGUIRewardsList) ----------
        // Every GUI has a phase at +0x1D04 (0 closed, 1 opening, 2 open = the per-frame update runs, 3 closing); a pending
        // open request is bit 0x10 of +0x2298. The send-all window is queued first as a GUI request (count sMhGUI+0xBD68,
        // see QueueBlock).
        private long _listUnit;
        private long _listScanFrame = -1000;

        private int ListBusy(out string info, out string key)
        {
            if (_listUnit != 0 && P(_listUnit) != _exe + RewardsListVtRva) _listUnit = 0;
            if (_listUnit == 0 && _frame - _listScanFrame >= 60)
            {
                _listScanFrame = _frame;
                _listUnit = FindListUnit();
            }
            if (_listUnit == 0) { info = key = "uGUIRewardsList not found in sMhGUI+0x278"; return -1; }
            if (!R(_listUnit + OffGuiPhase, out int ph) || !R(_listUnit + OffFlags2298, out uint fl))
            {
                info = key = $"uGUIRewardsList 0x{_listUnit:X} cannot be read";
                return -1;
            }
            info = $"uGUIRewardsList 0x{_listUnit:X} phase {ph} flags 0x{fl:X}";
            key = $"0x{_listUnit:X}:{ph}:{(fl & 0x10) != 0}";
            if (ph < 0 || ph > 3) return -1;
            return ph != 0 || (fl & 0x10) != 0 ? 1 : 0;
        }

        private long FindListUnit()
        {
            long g = P(_exe + SMhGuiRva);
            if (!Plausible(g) || !R(g + 0x268, out uint n) || n == 0 || n > 4096) return 0;
            long arr = P(g + 0x278);
            if (!Plausible(arr)) return 0;
            var buf = new byte[n * 8];
            if (!ReadBytes(arr, buf, buf.Length)) return 0;
            for (int i = 0; i < n; i++)
            {
                long u = BitConverter.ToInt64(buf, i * 8);
                if (Plausible(u) && P(u) == _exe + RewardsListVtRva) return u;
            }
            return 0;
        }

        // ---------- reading ----------
        private static bool ReadSnap(long gui, out Snap s)
        {
            s = default;
            bool ok = R(gui + OffState, out s.State) & R(gui + OffSub, out s.Sub) & R(gui + OffHidden, out s.Hidden)
                      & R(gui + OffGuiPhase, out s.Phase) & R(gui + OffInputFlags, out s.F229C) & R(gui + OffInput1, out s.In1)
                      & R(gui + OffInput2, out s.In2) & R(gui + OffTimerLimit, out s.Limit) & R(gui + OffOffered, out s.Offered);
            R(gui + OffSaved, out s.Saved);
            R(gui + OffMode, out s.Mode);
            R(gui + OffPerPage, out s.PerPage);
            R(gui + OffPage, out s.Page);
            R(gui + OffPages, out s.Pages);
            R(gui + OffPraiseOn, out s.PraiseOn);
            R(gui + OffPraiseCount, out s.PraiseCount);
            R(gui + Off21AB0, out s.B21AB0);
            R(gui + OffResultRows, out s.ResultRows);
            R(gui + OffTimerElapsed, out s.Elapsed);
            R(gui + OffZenny, out s.Zenny);
            R(gui + OffPoints, out s.Points);
            R(gui + OffHr, out s.Hr);
            R(gui + OffMr, out s.Mr);
            return ok;
        }

        private string SnapText(Snap s)
        {
            AnimDone(_gui, out var anim);
            return $"phase {s.Phase} hidden {s.Hidden} saved 0x{s.Saved:X} focus 22C1={s.In1} 22C2={s.In2} 229C=0x{s.F229C:X} | " +
                   $"mode {s.Mode} page {s.Page + 1}/{s.Pages} per page {s.PerPage} send-all offered {s.Offered} praise {s.PraiseOn}/{s.PraiseCount} " +
                   $"21AB0 {s.B21AB0} result rows {s.ResultRows} timer {s.Elapsed:0.###}/{s.Limit:0.###} | screen: zenny {s.Zenny} research points {s.Points} " +
                   $"HR points {s.Hr} MR points {s.Mr} | save data {UdText(_udLast)} | {QueueText()} | animation: {anim ?? "(cannot be read)"} | {_lastListInfo}";
        }

        private long Ud()
        {
            long s = P(_exe + SUserDataRva);
            if (!Plausible(s) || !R(s + 0xA0, out int idx) || idx < 0 || idx > 2) return 0;
            long b = P(s + 0xA8);
            return Plausible(b) ? b + idx * 0x26CC00L : 0;
        }

        private UdVals ReadUd()
        {
            var v = new UdVals();
            long ud = Ud();
            if (ud == 0) return v;
            v.Ok = R(ud + 0x94, out v.Zenny) & R(ud + 0x98, out v.Points) & R(ud + 0x9C, out v.Hr) & R(ud + 0xD8, out v.Mr);
            return v;
        }

        private static string UdText(UdVals v) =>
            v.Ok ? $"zenny {v.Zenny}, research points {v.Points}, HR points {v.Hr}, MR points {v.Mr}" : "(could not read)";

        private static string UdChange(UdVals a, UdVals b)
        {
            var parts = new List<string>();
            if (a.Zenny != b.Zenny) parts.Add($"zenny {a.Zenny} -> {b.Zenny} ({b.Zenny - a.Zenny:+#;-#;0})");
            if (a.Points != b.Points) parts.Add($"research points {a.Points} -> {b.Points} ({b.Points - a.Points:+#;-#;0})");
            if (a.Hr != b.Hr) parts.Add($"HR points {a.Hr} -> {b.Hr} ({b.Hr - a.Hr:+#;-#;0})");
            if (a.Mr != b.Mr) parts.Add($"MR points {a.Mr} -> {b.Mr} ({b.Mr - a.Mr:+#;-#;0})");
            return string.Join(", ", parts);
        }

        // ---------- quest events (only logged, with the thread, to compare with OnUpdate) ----------
        public void OnQuestComplete(int questId) { try { Write($"quest complete {questId} (thread {GetCurrentThreadId()})"); } catch { } }
        public void OnQuestFail(int questId) { try { Write($"quest fail {questId} (thread {GetCurrentThreadId()})"); } catch { } }
        public void OnQuestLeave(int questId) { try { Write($"quest leave {questId} (thread {GetCurrentThreadId()})"); } catch { } }
        public void OnQuestReturn(int questId) { try { Write($"quest return {questId} (thread {GetCurrentThreadId()})"); } catch { } }
    }
}
