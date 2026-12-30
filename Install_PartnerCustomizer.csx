// Install_PartnerCustomizer.csx
// Partner Customizer Mod v1.0 installer for Wife's Bedroom
// Target tool: UndertaleModTool v0.9.2.0 (Underanalyzer + CodeImportGroup API)

using System;
using System.IO;
using System.Text.RegularExpressions;
using UndertaleModLib;
using UndertaleModLib.Models;
using UndertaleModLib.Compiler;

EnsureDataLoaded();

const string ModMarker = "// [MOD: Partner Customizer]";
const string CreateCodeName = "gml_Object_oFutaMatingPress_Create_0";
const string DrawCodeName = "gml_Object_oFutaMatingPress_Draw_0";

// 1. Locate target code entries
UndertaleCode createCode = Data.Code.ByName(CreateCodeName);
UndertaleCode drawCode = Data.Code.ByName(DrawCodeName);

if (createCode == null || drawCode == null)
{
    ScriptError(
        "Required code entries were not found in this data.win:\n" +
        "  " + CreateCodeName + ": " + (createCode != null ? "OK" : "MISSING") + "\n" +
        "  " + DrawCodeName + ": " + (drawCode != null ? "OK" : "MISSING") + "\n\n" +
        "Make sure you opened data.win from Wife's Bedroom."
    );
    return;
}

// 2. Decompile both entries using UMT's active decompiler settings
string createText;
string drawText;
try
{
    createText = GetDecompiledText(createCode);
    drawText = GetDecompiledText(drawCode);
}
catch (Exception ex)
{
    ScriptError("Failed to decompile target scripts:\n" + ex.Message);
    return;
}

// Normalize line endings for reliable anchor matching
createText = createText.Replace("\r\n", "\n").Replace("\r", "\n");
drawText = drawText.Replace("\r\n", "\n").Replace("\r", "\n");

// 3. Guard against double installation (marker or previous manual edit)
if (createText.Contains(ModMarker) || drawText.Contains(ModMarker) || createText.Contains("global.mod_menu_open"))
{
    ScriptError(
        "Partner Customizer mod (or an older manual edit) appears to be installed already.\n\n" +
        "To reinstall cleanly, restore your original data.win.bak " +
        "(or run 'Verify integrity of game files' in Steam) and run this script again."
    );
    return;
}

// 4. Confirm installation
bool proceed = ScriptQuestion(
    "Install Partner Customizer Mod v1.0 into this data.win?\n\n" +
    "- A backup (data.win.bak) will be created if one does not exist yet.\n" +
    "- Patches Create_0 and Draw_0 of oFutaMatingPress using anchor matching.\n" +
    "- Press Tab in-game to open the menu after saving (File -> Save)."
);
if (!proceed)
    return;

// Helper: replace a single regex match safely without interpreting '$' in replacement
string ReplaceSingleAnchor(string source, string pattern, string replacement, string anchorLabel, out string error, int searchStart = 0, int maxDistance = -1)
{
    error = null;
    Regex regex = new Regex(pattern, RegexOptions.Multiline);
    MatchCollection matches = regex.Matches(source, searchStart);

    if (matches.Count == 0)
    {
        error = "Anchor not found: " + anchorLabel;
        return source;
    }

    Match target = matches[0];
    if (maxDistance >= 0)
    {
        if (target.Index - searchStart > maxDistance)
        {
            error = "Anchor found too far from expected block: " + anchorLabel;
            return source;
        }
    }
    else if (matches.Count > 1)
    {
        error = "Anchor is ambiguous (" + matches.Count + " matches): " + anchorLabel;
        return source;
    }

    return source.Substring(0, target.Index) + replacement + source.Substring(target.Index + target.Length);
}

// Optional hidden sprites check (prevents compile errors if removed by a game patch)
bool hasBody7 = Data.Sprites.ByName("sFutaMatingPress7") != null;
bool hasPortrait7 = Data.Sprites.ByName("sFutaPortrait7") != null;

string optBody7 = hasBody7 ? "\n    global.mod_list_body[array_length(global.mod_list_body)] = sFutaMatingPress7;" : "";
string optHair7 = hasBody7 ? "\n    global.mod_list_hair[array_length(global.mod_list_hair)] = sFutaMatingPress7;" : "";
string optBangs7 = hasPortrait7 ? "\n    global.mod_list_bangs[array_length(global.mod_list_bangs)] = sFutaPortrait7;" : "";

string modInitGml = @"// [MOD: Partner Customizer] v1.0 - globals and helper functions
if (!variable_global_exists(""mod_menu_open""))
{
    global.mod_menu_open = false;
    global.mod_tab = 0;
    global.mod_cursor = [0, 0, 0, 0, 0];

    // Tab 0: Look (-1 = Random / Auto)
    // mod_rare_mode: 0=Auto, 1=Off, 2=Any, 3..10=Specific rare type
    global.mod_rare_mode = 0;
    global.mod_sel_body = -1;
    global.mod_sel_hair = -1;
    global.mod_sel_face = -1;
    global.mod_sel_mouth = -1;
    global.mod_sel_bangs = -1;
    global.mod_sel_ears = -1;

    // Tab 1: Body
    global.mod_boob_size = -1;
    global.mod_alt_boobs = -1; // -1=Auto, 0=Default(-1), 1=Alt0, 2=Alt1, 3=Alt2
    global.mod_lactate = -1;   // -1=Auto, 0=Off, 1=On
    global.mod_ass_size = -1;
    global.mod_penis_len = -1;
    global.mod_penis_wid = -1;
    global.mod_ball_size = -1;
    global.mod_exceed_limits = false; // Disables all size clamps (may break game)

    // Tab 2: Skin & Hair (HSV 0..255)
    global.mod_skin_on = false;
    global.mod_skin_h = 30;
    global.mod_skin_s = 0;
    global.mod_skin_v = 200;

    global.mod_hair_on = false;
    global.mod_hair_h = 30;
    global.mod_hair_s = 0;
    global.mod_hair_v = 160;

    // Tab 3: Cum & Condom (HSV 0..255)
    global.mod_cum_on = false;
    global.mod_cum_h = 47;
    global.mod_cum_s = 50;
    global.mod_cum_v = 255;

    global.mod_cond_on = false;
    global.mod_cond_h = 128;
    global.mod_cond_s = 50;
    global.mod_cond_v = 255;

    // Tab 4: Stats & Misc
    global.mod_name_idx = -1;
    global.mod_personality = -1; // -1=Auto, 0=NORMAL, 1..9=JSON sets
    global.mod_moan_pitch = -1;
    global.mod_max_loads = -1;
    global.mod_rpg_bonus = -1;
    global.mod_intro_mode = -1;  // -1=Auto, 0=Off, 1=Always
    global.mod_custom_roll = -1; // -1=Auto, 0=Off, 1=Always

    // Rare mode labels and matching sprite order (matches rare_list in Create_0)
    global.mod_rare_labels = [
        ""Auto"", ""Off"", ""Any"",
        ""Devil"", ""Slime"", ""Android"", ""Furry"",
        ""Alien"", ""Clown"", ""Bunny"", ""Priestess""
    ];
    global.mod_rare_sprites = [
        sFutaMatingPressDevil, sFutaMatingPressSlime, sFutaMatingPressAndroid,
        sFutaMatingFurry, sFutaMatingPressAlien, sFutaMatingPressClown,
        sFutaMatingBunny, sFutaMatingPressPriestess
    ];

    // Extended sprite lists (normal + rare)
    global.mod_list_body = [
        sFutaMatingPress, sFutaMatingPress2, sFutaMatingPress3,
        sFutaMatingPress4, sFutaMatingPress5, sFutaMatingPress6,
        sFutaMatingPressDevil, sFutaMatingPressSlime, sFutaMatingPressAndroid,
        sFutaMatingFurry, sFutaMatingPressAlien, sFutaMatingPressClown,
        sFutaMatingBunny, sFutaMatingPressPriestess
    ];__OPTIONAL_BODY7__

    global.mod_list_hair = [
        sFutaMatingPress, sFutaMatingPress2, sFutaMatingPress3,
        sFutaMatingPress4, sFutaMatingPress5, sFutaMatingPress6,
        sFutaMatingPressAndroid, sFutaMatingPressDevil, sFutaMatingPressAlien,
        sFutaMatingPressClown, sFutaMatingPressSlime, sFutaMatingPressPriestess
    ];__OPTIONAL_HAIR7__

    global.mod_list_face = [
        sFutaEyes1, sFutaEyes2, sFutaEyes3, sFutaEyes4, sFutaEyes5, sFutaEyes6,
        sFutaEyesGlasses, sFutaEyesSlime, sFutaEyesSuccubus, sFutaEyesAlien
    ];

    global.mod_list_mouth = [
        sFutaMouthNormal, sFutaMouthNeutral, sFutaMouthFreckles,
        sFutaMouthLips, sFutaMouthLipsDark, sFutaMouthClown, sFutaMouthFurry
    ];

    global.mod_list_bangs = [
        sFutaPortrait1, sFutaPortrait2, sFutaPortrait3,
        sFutaPortrait4, sFutaPortrait5, sFutaPortrait6,
        sFutaPortraitAndroid, sFutaPortraitDevil, sFutaPortraitClown,
        sFutaPortraitPriestess, sFutaPortraitSlime, sFutaPortraitFurry,
        sFutaPortraitBunny, sFutaPortraitAlien
    ];__OPTIONAL_BANGS7__

    global.mod_list_ears = [
        sFutaMatingPress, sFutaMatingPress2, sFutaMatingPress3,
        sFutaMatingPress4, sFutaMatingPress5, sFutaMatingPress6,
        sFutaMatingPressSlime, sFutaMatingPressAndroid, sFutaMatingPressClown,
        sFutaMatingFurry, sFutaMatingPressDevil, sFutaMatingPressAlien
    ];

    global.mod_pers_labels = [
        ""NORMAL"", ""TOMBOY"", ""BRATTY"", ""SUBMISSIVE"",
        ""SLIME"", ""ANDROID"", ""CLOWN"", ""BUNNY GIRL"", ""PRIESTESS"", ""ALIEN""
    ];
    global.mod_pers_keys = [
        """", ""tomboy"", ""bratty"", ""submissive"",
        ""slime"", ""android"", ""clown"", ""bunny"", ""priestess"", ""alien""
    ];
    global.mod_pers_lang = [206, 207, 208, 209, 210, 211, 212, 213, -1, 214];
}

function func_mod_short_name(arg0)
{
    var s = sprite_get_name(arg0);
    s = string_replace(s, ""sFutaMatingPress"", """");
    s = string_replace(s, ""sFutaMating"", """");
    s = string_replace(s, ""sFutaPortrait"", """");
    s = string_replace(s, ""sFutaEyes"", """");
    s = string_replace(s, ""sFutaMouth"", """");
    if (s == """") s = ""1"";
    return s;
}

function func_mod_get_names()
{
    if (is_struct(random_names) && struct_exists(random_names, ""names""))
        return struct_get_from_hash(random_names, variable_get_hash(""names""));
    return [""???""];
}

function func_mod_apply_personality(arg0)
{
    if (arg0 < 0 || arg0 >= array_length(global.mod_pers_keys)) return;
    dialogue_set_top = -1;
    if (arg0 == 0)
    {
        personality_name = func_set_lang(206, ""NORMAL"");
    }
    else
    {
        if (global.mod_pers_lang[arg0] != -1)
            personality_name = func_set_lang(global.mod_pers_lang[arg0], global.mod_pers_labels[arg0]);
        else
            personality_name = global.mod_pers_labels[arg0];

        var pkey = global.mod_pers_keys[arg0];
        if (is_struct(dialogue_json_list) && struct_exists(dialogue_json_list, pkey))
            func_get_dialogue_json(struct_get_from_hash(dialogue_json_list, variable_get_hash(pkey)));
    }
}

function func_mod_sync_derived()
{
    if (top_sprite == sFutaMatingPressAlien)
        nipple_offset = (alt_boobs == 2) ? [40, 62] : [36, 56];
    else
        nipple_offset = (alt_boobs == 2) ? [34, 62] : [28, 56];

    var _is_rare = (
        top_sprite == sFutaMatingPressSlime ||
        top_sprite == sFutaMatingPressAndroid ||
        top_sprite == sFutaMatingPressClown ||
        top_sprite == sFutaMatingBunny ||
        top_sprite == sFutaMatingPressPriestess ||
        top_sprite == sFutaMatingFurry ||
        top_sprite == sFutaMatingPressDevil ||
        top_sprite == sFutaMatingPressAlien
    );
    orgasm_pumps_max = (_is_rare ? 30 : 20) * (top_penis_length * top_penis_width);

    if (global.mod_rpg_bonus != -1)
        rpg_enemy_level = round(max(rpg_level, rpg_level * top_penis_width * top_penis_length * ball_size * top_boob_size * top_ass_size) + global.mod_rpg_bonus);

    current_session.lover_name = top_name;
    base_ass_size = top_ass_size;
    base_penis_width = top_penis_width;
    base_penis_length = top_penis_length;
    base_boob_size = top_boob_size;
    base_ball_size = ball_size;
    base_max_loads = max_loads;
    base_pumps_max = orgasm_pumps_max;
    base_top_skin = top_skin;
    base_top_hair = top_hair;
    base_cum_color = cum_color;
    base_egg_color = egg_color;

    top_dialogue_color = 16777215;
    if (color_get_saturation(top_hair) > 0)
        top_dialogue_color = top_hair;
    if (color_get_saturation(top_skin) > 0)
        top_dialogue_color = top_skin;
}

function func_mod_apply_rare_preview(arg0)
{
    top_sprite = arg0;
    rare = true;
    sperm_sprite = sImpregnationSperm;

    // Reset unlocked parts so traits from a previous rare archetype do not linger
    if (global.mod_sel_hair == -1)
        hair_sprite = ds_list_find_value(random_hair_normal, irandom(ds_list_size(random_hair_normal) - 1));
    if (global.mod_sel_face == -1)
        face_sprite = ds_list_find_value(random_face_normal, irandom(ds_list_size(random_face_normal) - 1));
    if (global.mod_sel_mouth == -1)
        mouth_sprite = ds_list_find_value(random_mouth_normal, irandom(ds_list_size(random_mouth_normal) - 1));
    if (global.mod_sel_bangs == -1)
        bangs_sprite = ds_list_find_value(random_bangs_normal, irandom(ds_list_size(random_bangs_normal) - 1));
    if (global.mod_sel_ears == -1)
        ears_sprite = ds_list_find_value(random_ears_normal, irandom(ds_list_size(random_ears_normal) - 1));

    if (!global.mod_skin_on) top_skin = 16777215;
    if (!global.mod_hair_on) top_hair = 16777215;
    if (!global.mod_cum_on) cum_color = 13497599;
    if (global.mod_personality == -1) func_mod_apply_personality(0);

    // Apply rare visual defaults and dialogue set matching func_randomize_top()
    switch (arg0)
    {
        case sFutaMatingPressSlime:
            hair_sprite = sFutaMatingPressSlime;
            top_skin = make_color_hsv(irandom(255), 100, 255);
            top_hair = top_skin;
            cum_color = top_skin;
            face_sprite = sFutaEyesSlime;
            mouth_sprite = choose(sFutaMouthNormal, sFutaMouthFreckles);
            bangs_sprite = sFutaPortraitSlime;
            ears_sprite = top_sprite;
            if (global.mod_personality == -1) func_mod_apply_personality(4);
            break;

        case sFutaMatingPressAndroid:
            cum_color = make_color_hsv(irandom(255), 100, 255);
            top_hair = merge_color(cum_color, 16777215, 0.5);
            top_skin = 16777215;
            sperm_sprite = sImpregnationSpermMecha;
            ears_sprite = top_sprite;
            if (global.mod_personality == -1) func_mod_apply_personality(5);
            break;

        case sFutaMatingPressClown:
            top_hair = make_color_hsv(irandom(255), 100, 255);
            top_skin = 16777215;
            ears_sprite = top_sprite;
            mouth_sprite = sFutaMouthClown;
            if (global.mod_personality == -1) func_mod_apply_personality(6);
            break;

        case sFutaMatingBunny:
            mouth_sprite = sFutaMouthLips;
            if (global.mod_personality == -1) func_mod_apply_personality(7);
            break;

        case sFutaMatingPressPriestess:
            mouth_sprite = sFutaMouthLipsDark;
            hair_sprite = sFutaMatingPressPriestess;
            if (global.mod_personality == -1) func_mod_apply_personality(8);
            break;

        case sFutaMatingFurry:
            top_skin = make_color_hsv(choose(random_range(0, 25), random_range(150, 170)), random_range(0, 150), random_range(200, 255));
            top_hair = merge_color(c_white, top_skin, 0.5);
            mouth_sprite = sFutaMouthFurry;
            ears_sprite = top_sprite;
            break;

        case sFutaMatingPressDevil:
            var devil_color = make_color_hsv(random_range(200, 255), 225, 255);
            top_skin = merge_color(16777215, devil_color, 0.5);
            top_hair = 16777215;
            face_sprite = sFutaEyesSuccubus;
            ears_sprite = top_sprite;
            break;

        case sFutaMatingPressAlien:
            var alien_color = make_color_hsv(random_range(100, 125), 225, 255);
            top_skin = merge_color(16777215, alien_color, 0.5);
            top_hair = 16777215;
            cum_color = merge_color(top_skin, c_white, 0.5);
            sperm_sprite = sImpregnationSpermAlien;
            face_sprite = sFutaEyesAlien;
            ears_sprite = top_sprite;
            if (global.mod_personality == -1) func_mod_apply_personality(9);
            break;
    }

    // Re-apply manually locked appearance and color overrides
    if (global.mod_sel_hair != -1)
        hair_sprite = global.mod_list_hair[clamp(global.mod_sel_hair, 0, array_length(global.mod_list_hair) - 1)];
    if (global.mod_sel_face != -1)
        face_sprite = global.mod_list_face[clamp(global.mod_sel_face, 0, array_length(global.mod_list_face) - 1)];
    if (global.mod_sel_mouth != -1)
        mouth_sprite = global.mod_list_mouth[clamp(global.mod_sel_mouth, 0, array_length(global.mod_list_mouth) - 1)];
    if (global.mod_sel_bangs != -1)
        bangs_sprite = global.mod_list_bangs[clamp(global.mod_sel_bangs, 0, array_length(global.mod_list_bangs) - 1)];
    if (global.mod_sel_ears != -1)
        ears_sprite = global.mod_list_ears[clamp(global.mod_sel_ears, 0, array_length(global.mod_list_ears) - 1)];

    if (global.mod_skin_on)
        top_skin = make_color_hsv(global.mod_skin_h, global.mod_skin_s, global.mod_skin_v);
    if (global.mod_hair_on)
        top_hair = make_color_hsv(global.mod_hair_h, global.mod_hair_s, global.mod_hair_v);
    if (global.mod_cum_on)
        cum_color = make_color_hsv(global.mod_cum_h, global.mod_cum_s, global.mod_cum_v);

    func_mod_sync_derived();
}"
    .Replace("__OPTIONAL_BODY7__", optBody7)
    .Replace("__OPTIONAL_HAIR7__", optHair7)
    .Replace("__OPTIONAL_BANGS7__", optBangs7);

string modOverridesGml = @"    // ================= MOD: APPLY MANUAL OVERRIDES =================
    if (global.mod_sel_hair != -1)
        hair_sprite = global.mod_list_hair[clamp(global.mod_sel_hair, 0, array_length(global.mod_list_hair) - 1)];
    if (global.mod_sel_face != -1)
        face_sprite = global.mod_list_face[clamp(global.mod_sel_face, 0, array_length(global.mod_list_face) - 1)];
    if (global.mod_sel_mouth != -1)
        mouth_sprite = global.mod_list_mouth[clamp(global.mod_sel_mouth, 0, array_length(global.mod_list_mouth) - 1)];
    if (global.mod_sel_bangs != -1)
        bangs_sprite = global.mod_list_bangs[clamp(global.mod_sel_bangs, 0, array_length(global.mod_list_bangs) - 1)];
    if (global.mod_sel_ears != -1)
        ears_sprite = global.mod_list_ears[clamp(global.mod_sel_ears, 0, array_length(global.mod_list_ears) - 1)];

    if (global.mod_boob_size != -1) top_boob_size = global.mod_boob_size;
    if (global.mod_ass_size != -1) top_ass_size = global.mod_ass_size;
    if (global.mod_penis_len != -1) top_penis_length = global.mod_penis_len;
    if (global.mod_penis_wid != -1) top_penis_width = global.mod_penis_wid;
    if (global.mod_ball_size != -1) ball_size = global.mod_ball_size;

    if (global.mod_alt_boobs != -1) alt_boobs = global.mod_alt_boobs - 1;
    if (global.mod_lactate != -1) lactate = (global.mod_lactate == 1);

    if (global.mod_skin_on)
        top_skin = make_color_hsv(global.mod_skin_h, global.mod_skin_s, global.mod_skin_v);
    if (global.mod_hair_on)
        top_hair = make_color_hsv(global.mod_hair_h, global.mod_hair_s, global.mod_hair_v);
    if (global.mod_cum_on)
        cum_color = make_color_hsv(global.mod_cum_h, global.mod_cum_s, global.mod_cum_v);
    if (global.mod_cond_on)
        condom_color = make_color_hsv(global.mod_cond_h, global.mod_cond_s, global.mod_cond_v);

    if (global.mod_name_idx != -1)
    {
        var _mnames = func_mod_get_names();
        top_name = string(_mnames[clamp(global.mod_name_idx, 0, array_length(_mnames) - 1)]);
        current_session.lover_name = top_name;
    }

    if (global.mod_personality != -1)
        func_mod_apply_personality(global.mod_personality);

    if (global.mod_moan_pitch != -1)
        moan_pitch = global.mod_moan_pitch;

    if (global.mod_max_loads != -1)
        max_loads = global.mod_max_loads;

    func_mod_sync_derived();
    // ================= END MOD OVERRIDES =================
";
string modDrawGml = @"// [MOD: Partner Customizer] v1.0 - menu input and rendering
// ================= MOD: MENU INPUT =================
if (keyboard_check_pressed(vk_tab))
{
    global.mod_menu_open = !global.mod_menu_open;
}

if (global.mod_menu_open)
{
    var tab_names = [""Look"", ""Body"", ""Skin"", ""Cum"", ""Stat""];
    var tab_rows = [7, 8, 8, 8, 7];
    var tab_count = array_length(tab_names);

    // Shift is reserved strictly as a fast-step modifier when editing values
    var fast = keyboard_check(vk_shift);

    // Switch pages: Q / E
    if (keyboard_check_pressed(ord(""E"")))
        global.mod_tab = (global.mod_tab + 1) % tab_count;
    if (keyboard_check_pressed(ord(""Q"")))
        global.mod_tab = (global.mod_tab - 1 + tab_count) % tab_count;

    var t = global.mod_tab;
    var row_count = tab_rows[t];
    global.mod_cursor[t] = clamp(global.mod_cursor[t], 0, row_count - 1);

    // Row navigation: Up / Down
    if (keyboard_check_pressed(vk_down))
        global.mod_cursor[t] = (global.mod_cursor[t] + 1) % row_count;
    if (keyboard_check_pressed(vk_up))
        global.mod_cursor[t] = (global.mod_cursor[t] - 1 + row_count) % row_count;

    var cur = global.mod_cursor[t];

    // Re-roll partner using locked overrides: F3
    if (keyboard_check_pressed(vk_f3))
        func_randomize_top();

    // Edit value: Left / Right, reset row to Auto: R
    var delta = 0;
    if (keyboard_check_pressed(vk_right)) delta = 1;
    if (keyboard_check_pressed(vk_left)) delta = -1;
    var reset_row = keyboard_check_pressed(ord(""R""));

    var step_sz = fast ? 0.10 : 0.05;
    var step_body = (global.mod_exceed_limits && fast) ? 0.50 : step_sz;
    var step_col = fast ? 15 : 3;
    var step_int = fast ? 5 : 1;

    if (delta != 0 || reset_row)
    {
        switch (t)
        {
            // ---------- TAB 0: LOOK ----------
            case 0:
                switch (cur)
                {
                    case 0: // Rare mode / specific rare type
                        var _rc = array_length(global.mod_rare_labels);
                        global.mod_rare_mode = reset_row ? 0 : (global.mod_rare_mode + delta + _rc) % _rc;
                        var _rspr = -1;
                        if (global.mod_rare_mode == 2)
                        {
                            global.mod_sel_body = -1;
                            _rspr = global.mod_rare_sprites[irandom(array_length(global.mod_rare_sprites) - 1)];
                            func_mod_apply_rare_preview(_rspr);
                        }
                        else if (global.mod_rare_mode >= 3)
                        {
                            global.mod_sel_body = -1;
                            _rspr = global.mod_rare_sprites[global.mod_rare_mode - 3];
                            func_mod_apply_rare_preview(_rspr);
                        }
                        break;
                    case 1: // Body
                        global.mod_sel_body = reset_row ? -1 : clamp(global.mod_sel_body + delta, -1, array_length(global.mod_list_body) - 1);
                        if (global.mod_sel_body != -1)
                        {
                            top_sprite = global.mod_list_body[global.mod_sel_body];
                            if (top_sprite == sFutaMatingPressAlien) sperm_sprite = sImpregnationSpermAlien;
                            else if (top_sprite == sFutaMatingPressAndroid) sperm_sprite = sImpregnationSpermMecha;
                            else sperm_sprite = sImpregnationSperm;
                            func_mod_sync_derived();
                        }
                        break;
                    case 2: // Hair
                        global.mod_sel_hair = reset_row ? -1 : clamp(global.mod_sel_hair + delta, -1, array_length(global.mod_list_hair) - 1);
                        if (global.mod_sel_hair != -1) hair_sprite = global.mod_list_hair[global.mod_sel_hair];
                        break;
                    case 3: // Face
                        global.mod_sel_face = reset_row ? -1 : clamp(global.mod_sel_face + delta, -1, array_length(global.mod_list_face) - 1);
                        if (global.mod_sel_face != -1) face_sprite = global.mod_list_face[global.mod_sel_face];
                        break;
                    case 4: // Mouth
                        global.mod_sel_mouth = reset_row ? -1 : clamp(global.mod_sel_mouth + delta, -1, array_length(global.mod_list_mouth) - 1);
                        if (global.mod_sel_mouth != -1) mouth_sprite = global.mod_list_mouth[global.mod_sel_mouth];
                        break;
                    case 5: // Bangs
                        global.mod_sel_bangs = reset_row ? -1 : clamp(global.mod_sel_bangs + delta, -1, array_length(global.mod_list_bangs) - 1);
                        if (global.mod_sel_bangs != -1) bangs_sprite = global.mod_list_bangs[global.mod_sel_bangs];
                        break;
                    case 6: // Ears
                        global.mod_sel_ears = reset_row ? -1 : clamp(global.mod_sel_ears + delta, -1, array_length(global.mod_list_ears) - 1);
                        if (global.mod_sel_ears != -1) ears_sprite = global.mod_list_ears[global.mod_sel_ears];
                        break;
                }
                break;

            // ---------- TAB 1: BODY ----------
            case 1:
                switch (cur)
                {
                    case 0: // Boob Size
                        if (reset_row) global.mod_boob_size = -1;
                        else
                        {
                            var _b = (global.mod_boob_size == -1) ? (round(top_boob_size * 20) / 20) : global.mod_boob_size;
                            var _nb = round((_b + delta * step_body) * 100) / 100;
                            global.mod_boob_size = global.mod_exceed_limits ? _nb : clamp(_nb, 0.70, 1.40);
                            top_boob_size = global.mod_boob_size;
                            func_mod_sync_derived();
                        }
                        break;
                    case 1: // Alt Boobs
                        global.mod_alt_boobs = reset_row ? -1 : clamp(global.mod_alt_boobs + delta, -1, 3);
                        if (global.mod_alt_boobs != -1)
                        {
                            alt_boobs = global.mod_alt_boobs - 1;
                            func_mod_sync_derived();
                        }
                        break;
                    case 2: // Lactate
                        global.mod_lactate = reset_row ? -1 : clamp(global.mod_lactate + delta, -1, 1);
                        if (global.mod_lactate != -1) lactate = (global.mod_lactate == 1);
                        break;
                    case 3: // Ass Size
                        if (reset_row) global.mod_ass_size = -1;
                        else
                        {
                            var _a = (global.mod_ass_size == -1) ? (round(top_ass_size * 20) / 20) : global.mod_ass_size;
                            var _na = round((_a + delta * step_body) * 100) / 100;
                            global.mod_ass_size = global.mod_exceed_limits ? _na : clamp(_na, 0.70, 1.40);
                            top_ass_size = global.mod_ass_size;
                            func_mod_sync_derived();
                        }
                        break;
                    case 4: // Penis Length
                        if (reset_row) global.mod_penis_len = -1;
                        else
                        {
                            var _pl = (global.mod_penis_len == -1) ? (round(top_penis_length * 20) / 20) : global.mod_penis_len;
                            var _npl = round((_pl + delta * step_body) * 100) / 100;
                            global.mod_penis_len = global.mod_exceed_limits ? _npl : clamp(_npl, 0.70, 1.50);
                            top_penis_length = global.mod_penis_len;
                            func_mod_sync_derived();
                        }
                        break;
                    case 5: // Penis Width
                        if (reset_row) global.mod_penis_wid = -1;
                        else
                        {
                            var _pw = (global.mod_penis_wid == -1) ? (round(top_penis_width * 20) / 20) : global.mod_penis_wid;
                            var _npw = round((_pw + delta * step_body) * 100) / 100;
                            global.mod_penis_wid = global.mod_exceed_limits ? _npw : clamp(_npw, 0.70, 1.50);
                            top_penis_width = global.mod_penis_wid;
                            func_mod_sync_derived();
                        }
                        break;
                    case 6: // Ball Size
                        if (reset_row) global.mod_ball_size = -1;
                        else
                        {
                            var _bs = (global.mod_ball_size == -1) ? (round(ball_size * 20) / 20) : global.mod_ball_size;
                            var _nbs = round((_bs + delta * step_body) * 100) / 100;
                            global.mod_ball_size = global.mod_exceed_limits ? _nbs : clamp(_nbs, 0.70, 1.50);
                            ball_size = global.mod_ball_size;
                            func_mod_sync_derived();
                        }
                        break;
                    case 7: // Exceed limits toggle (removes size bounds)
                        global.mod_exceed_limits = reset_row ? false : !global.mod_exceed_limits;
                        if (!global.mod_exceed_limits)
                        {
                            // Clamp active manual overrides back into default game limits
                            if (global.mod_boob_size != -1) { global.mod_boob_size = clamp(global.mod_boob_size, 0.70, 1.40); top_boob_size = global.mod_boob_size; }
                            if (global.mod_ass_size != -1) { global.mod_ass_size = clamp(global.mod_ass_size, 0.70, 1.40); top_ass_size = global.mod_ass_size; }
                            if (global.mod_penis_len != -1) { global.mod_penis_len = clamp(global.mod_penis_len, 0.70, 1.50); top_penis_length = global.mod_penis_len; }
                            if (global.mod_penis_wid != -1) { global.mod_penis_wid = clamp(global.mod_penis_wid, 0.70, 1.50); top_penis_width = global.mod_penis_wid; }
                            if (global.mod_ball_size != -1) { global.mod_ball_size = clamp(global.mod_ball_size, 0.70, 1.50); ball_size = global.mod_ball_size; }
                            func_mod_sync_derived();
                        }
                        break;
                }
                break;

            // ---------- TAB 2: SKIN & HAIR ----------
            case 2:
                switch (cur)
                {
                    case 0: // Skin Mode
                        if (reset_row) global.mod_skin_on = false;
                        else
                        {
                            global.mod_skin_on = !global.mod_skin_on;
                            if (global.mod_skin_on)
                            {
                                global.mod_skin_h = round(color_get_hue(top_skin));
                                global.mod_skin_s = round(color_get_saturation(top_skin));
                                global.mod_skin_v = round(color_get_value(top_skin));
                            }
                        }
                        break;
                    case 1: // Skin Hue
                        global.mod_skin_on = true;
                        global.mod_skin_h = (global.mod_skin_h + delta * step_col + 256) % 256;
                        break;
                    case 2: // Skin Saturation
                        global.mod_skin_on = true;
                        global.mod_skin_s = clamp(global.mod_skin_s + delta * step_col, 0, 255);
                        break;
                    case 3: // Skin Value
                        global.mod_skin_on = true;
                        global.mod_skin_v = clamp(global.mod_skin_v + delta * step_col, 0, 255);
                        break;
                    case 4: // Hair Mode
                        if (reset_row) global.mod_hair_on = false;
                        else
                        {
                            global.mod_hair_on = !global.mod_hair_on;
                            if (global.mod_hair_on)
                            {
                                global.mod_hair_h = round(color_get_hue(top_hair));
                                global.mod_hair_s = round(color_get_saturation(top_hair));
                                global.mod_hair_v = round(color_get_value(top_hair));
                            }
                        }
                        break;
                    case 5: // Hair Hue
                        global.mod_hair_on = true;
                        global.mod_hair_h = (global.mod_hair_h + delta * step_col + 256) % 256;
                        break;
                    case 6: // Hair Saturation
                        global.mod_hair_on = true;
                        global.mod_hair_s = clamp(global.mod_hair_s + delta * step_col, 0, 255);
                        break;
                    case 7: // Hair Value
                        global.mod_hair_on = true;
                        global.mod_hair_v = clamp(global.mod_hair_v + delta * step_col, 0, 255);
                        break;
                }
                if (global.mod_skin_on) top_skin = make_color_hsv(global.mod_skin_h, global.mod_skin_s, global.mod_skin_v);
                if (global.mod_hair_on) top_hair = make_color_hsv(global.mod_hair_h, global.mod_hair_s, global.mod_hair_v);
                func_mod_sync_derived();
                break;

            // ---------- TAB 3: CUM & CONDOM ----------
            case 3:
                switch (cur)
                {
                    case 0: // Cum Mode
                        if (reset_row) global.mod_cum_on = false;
                        else
                        {
                            global.mod_cum_on = !global.mod_cum_on;
                            if (global.mod_cum_on)
                            {
                                global.mod_cum_h = round(color_get_hue(cum_color));
                                global.mod_cum_s = round(color_get_saturation(cum_color));
                                global.mod_cum_v = round(color_get_value(cum_color));
                            }
                        }
                        break;
                    case 1: // Cum Hue
                        global.mod_cum_on = true;
                        global.mod_cum_h = (global.mod_cum_h + delta * step_col + 256) % 256;
                        break;
                    case 2: // Cum Saturation
                        global.mod_cum_on = true;
                        global.mod_cum_s = clamp(global.mod_cum_s + delta * step_col, 0, 255);
                        break;
                    case 3: // Cum Value
                        global.mod_cum_on = true;
                        global.mod_cum_v = clamp(global.mod_cum_v + delta * step_col, 0, 255);
                        break;
                    case 4: // Condom Mode
                        if (reset_row) global.mod_cond_on = false;
                        else
                        {
                            global.mod_cond_on = !global.mod_cond_on;
                            if (global.mod_cond_on)
                            {
                                global.mod_cond_h = round(color_get_hue(condom_color));
                                global.mod_cond_s = round(color_get_saturation(condom_color));
                                global.mod_cond_v = round(color_get_value(condom_color));
                            }
                        }
                        break;
                    case 5: // Condom Hue
                        global.mod_cond_on = true;
                        global.mod_cond_h = (global.mod_cond_h + delta * step_col + 256) % 256;
                        break;
                    case 6: // Condom Saturation
                        global.mod_cond_on = true;
                        global.mod_cond_s = clamp(global.mod_cond_s + delta * step_col, 0, 255);
                        break;
                    case 7: // Condom Value
                        global.mod_cond_on = true;
                        global.mod_cond_v = clamp(global.mod_cond_v + delta * step_col, 0, 255);
                        break;
                }
                if (global.mod_cum_on) cum_color = make_color_hsv(global.mod_cum_h, global.mod_cum_s, global.mod_cum_v);
                if (global.mod_cond_on) condom_color = make_color_hsv(global.mod_cond_h, global.mod_cond_s, global.mod_cond_v);
                func_mod_sync_derived();
                break;

            // ---------- TAB 4: STATS & MISC ----------
            case 4:
                switch (cur)
                {
                    case 0: // Name
                        var _nlist = func_mod_get_names();
                        var _nmax = max(0, array_length(_nlist) - 1);
                        global.mod_name_idx = reset_row ? -1 : clamp(global.mod_name_idx + delta * step_int, -1, _nmax);
                        if (global.mod_name_idx != -1)
                        {
                            top_name = string(_nlist[global.mod_name_idx]);
                            current_session.lover_name = top_name;
                        }
                        break;
                    case 1: // Personality
                        global.mod_personality = reset_row ? -1 : clamp(global.mod_personality + delta, -1, array_length(global.mod_pers_labels) - 1);
                        if (global.mod_personality != -1)
                            func_mod_apply_personality(global.mod_personality);
                        break;
                    case 2: // Moan Pitch
                        if (reset_row) global.mod_moan_pitch = -1;
                        else
                        {
                            var _mp = (global.mod_moan_pitch == -1) ? 1.00 : global.mod_moan_pitch;
                            global.mod_moan_pitch = clamp(round((_mp + delta * step_sz) * 100) / 100, 0.50, 1.50);
                            moan_pitch = global.mod_moan_pitch;
                        }
                        break;
                    case 3: // Max Loads
                        if (reset_row) global.mod_max_loads = -1;
                        else
                        {
                            var _ml = (global.mod_max_loads == -1) ? max_loads : global.mod_max_loads;
                            global.mod_max_loads = clamp(_ml + delta * step_int, 1, 99);
                            max_loads = global.mod_max_loads;
                            func_mod_sync_derived();
                        }
                        break;
                    case 4: // RPG Bonus
                        if (reset_row) global.mod_rpg_bonus = -1;
                        else
                        {
                            var _rb = (global.mod_rpg_bonus == -1) ? 0 : global.mod_rpg_bonus;
                            global.mod_rpg_bonus = clamp(_rb + delta * step_int, 0, 20);
                            func_mod_sync_derived();
                        }
                        break;
                    case 5: // Intro Line
                        global.mod_intro_mode = reset_row ? -1 : clamp(global.mod_intro_mode + delta, -1, 1);
                        break;
                    case 6: // Startup Custom Roll
                        global.mod_custom_roll = reset_row ? -1 : clamp(global.mod_custom_roll + delta, -1, 1);
                        break;
                }
                break;
        }
    }

    // ================= MOD: DRAW MENU =================
    var cam_x = 0;
    var cam_y = 0;
    if (view_enabled && view_visible[0])
    {
        var cam = view_camera[0];
        cam_x = camera_get_view_x(cam);
        cam_y = camera_get_view_y(cam);
    }

    var bx = cam_x + 16;
    var by = cam_y + 16;
    var bw = 340;
    var show_limit_warn = (t == 1 && (global.mod_exceed_limits || cur == 7));
    var bh = show_limit_warn ? 245 : 225;

    var prev_alpha = draw_get_alpha();
    var prev_color = draw_get_color();
    var prev_halign = draw_get_halign();
    var prev_valign = draw_get_valign();

    draw_set_halign(fa_left);
    draw_set_valign(fa_top);

    // Background and border
    draw_set_alpha(0.85);
    draw_set_color(c_black);
    draw_rectangle(bx, by, bx + bw, by + bh, false);
    draw_set_alpha(1);
    draw_set_color(c_white);
    draw_rectangle(bx, by, bx + bw, by + bh, true);

    // Page header bar
    var tx = bx + 10;
    for (var i = 0; i < tab_count; i++)
    {
        draw_set_color((i == t) ? c_yellow : c_ltgray);
        var tab_str = (i == t) ? (""["" + tab_names[i] + ""]"") : ("" "" + tab_names[i] + "" "");
        draw_text(tx, by + 7, tab_str);
        tx += 64;
    }
    draw_set_color(c_white);
    draw_line(bx, by + 27, bx + bw, by + 27);

    // Build rows for the active page
    var labels = [];
    var vals = [];
    switch (t)
    {
        case 0:
            labels = [""Rare"", ""Body"", ""Hair"", ""Face"", ""Mouth"", ""Bangs"", ""Ears""];
            vals = [
                global.mod_rare_labels[clamp(global.mod_rare_mode, 0, array_length(global.mod_rare_labels) - 1)],
                (global.mod_sel_body == -1) ? ""Random"" : func_mod_short_name(global.mod_list_body[global.mod_sel_body]),
                (global.mod_sel_hair == -1) ? ""Random"" : func_mod_short_name(global.mod_list_hair[global.mod_sel_hair]),
                (global.mod_sel_face == -1) ? ""Random"" : func_mod_short_name(global.mod_list_face[global.mod_sel_face]),
                (global.mod_sel_mouth == -1) ? ""Random"" : func_mod_short_name(global.mod_list_mouth[global.mod_sel_mouth]),
                (global.mod_sel_bangs == -1) ? ""Random"" : func_mod_short_name(global.mod_list_bangs[global.mod_sel_bangs]),
                (global.mod_sel_ears == -1) ? ""Random"" : func_mod_short_name(global.mod_list_ears[global.mod_sel_ears])
            ];
            break;

        case 1:
            var _ab = [""Auto"", ""Default"", ""Alt 0"", ""Alt 1"", ""Alt 2""];
            var _lc = [""Auto"", ""Off"", ""On""];
            labels = [""Boobs"", ""Alt Boobs"", ""Lactate"", ""Ass"", ""Dick Len"", ""Dick Wid"", ""Balls"", ""Exceed limits""];
            vals = [
                (global.mod_boob_size == -1) ? ""Auto"" : string_format(global.mod_boob_size, 1, 2),
                _ab[global.mod_alt_boobs + 1],
                _lc[global.mod_lactate + 1],
                (global.mod_ass_size == -1) ? ""Auto"" : string_format(global.mod_ass_size, 1, 2),
                (global.mod_penis_len == -1) ? ""Auto"" : string_format(global.mod_penis_len, 1, 2),
                (global.mod_penis_wid == -1) ? ""Auto"" : string_format(global.mod_penis_wid, 1, 2),
                (global.mod_ball_size == -1) ? ""Auto"" : string_format(global.mod_ball_size, 1, 2),
                global.mod_exceed_limits ? ""ON [!]"" : ""Off""
            ];
            break;

        case 2:
            labels = [""Skin"", ""Skin H"", ""Skin S"", ""Skin V"", ""Hair"", ""Hair H"", ""Hair S"", ""Hair V""];
            vals = [
                global.mod_skin_on ? ""Custom"" : ""Auto"",
                string(global.mod_skin_h),
                string(global.mod_skin_s),
                string(global.mod_skin_v),
                global.mod_hair_on ? ""Custom"" : ""Auto"",
                string(global.mod_hair_h),
                string(global.mod_hair_s),
                string(global.mod_hair_v)
            ];
            break;

        case 3:
            labels = [""Cum"", ""Cum H"", ""Cum S"", ""Cum V"", ""Condom"", ""Cond H"", ""Cond S"", ""Cond V""];
            vals = [
                global.mod_cum_on ? ""Custom"" : ""Auto"",
                string(global.mod_cum_h),
                string(global.mod_cum_s),
                string(global.mod_cum_v),
                global.mod_cond_on ? ""Custom"" : ""Auto"",
                string(global.mod_cond_h),
                string(global.mod_cond_s),
                string(global.mod_cond_v)
            ];
            break;

        case 4:
            var _nm = func_mod_get_names();
            var _tri = [""Auto"", ""Off"", ""Always""];
            labels = [""Name"", ""Persona"", ""Pitch"", ""Max Loads"", ""RPG Bonus"", ""Intro"", ""StartCust""];
            vals = [
                (global.mod_name_idx == -1) ? ""Auto"" : string(_nm[clamp(global.mod_name_idx, 0, array_length(_nm) - 1)]),
                (global.mod_personality == -1) ? ""Auto"" : global.mod_pers_labels[global.mod_personality],
                (global.mod_moan_pitch == -1) ? ""Auto"" : string_format(global.mod_moan_pitch, 1, 2),
                (global.mod_max_loads == -1) ? ""Auto"" : string(global.mod_max_loads),
                (global.mod_rpg_bonus == -1) ? ""Auto"" : (""+"" + string(global.mod_rpg_bonus)),
                _tri[global.mod_intro_mode + 1],
                _tri[global.mod_custom_roll + 1]
            ];
            break;
    }

    // Draw rows
    for (var i = 0; i < array_length(labels); i++)
    {
        var yy = by + 35 + i * 20;
        var prefix = (cur == i) ? ""> "" : ""  "";
        var row_col = (cur == i) ? c_yellow : c_white;
        if (t == 1 && i == 7 && global.mod_exceed_limits)
            row_col = (cur == i) ? c_orange : c_red;
        draw_set_color(row_col);
        draw_text(bx + 12, yy, prefix + labels[i] + "": < "" + vals[i] + "" >"");
    }

    // Color preview swatches for Skin and Cum pages
    if (t == 2)
    {
        draw_set_color(top_skin);
        draw_rectangle(bx + bw - 34, by + 37, bx + bw - 14, by + 51, false);
        draw_set_color(c_white);
        draw_rectangle(bx + bw - 34, by + 37, bx + bw - 14, by + 51, true);

        draw_set_color(top_hair);
        draw_rectangle(bx + bw - 34, by + 117, bx + bw - 14, by + 131, false);
        draw_set_color(c_white);
        draw_rectangle(bx + bw - 34, by + 117, bx + bw - 14, by + 131, true);
    }
    if (t == 3)
    {
        draw_set_color(cum_color);
        draw_rectangle(bx + bw - 34, by + 37, bx + bw - 14, by + 51, false);
        draw_set_color(c_white);
        draw_rectangle(bx + bw - 34, by + 37, bx + bw - 14, by + 51, true);

        draw_set_color(condom_color);
        draw_rectangle(bx + bw - 34, by + 117, bx + bw - 14, by + 131, false);
        draw_set_color(c_white);
        draw_rectangle(bx + bw - 34, by + 117, bx + bw - 14, by + 131, true);
    }

    // Controls hint
    draw_set_color(c_ltgray);
    draw_text(bx + 12, by + 201, ""Q/E:Page  Arrows(+Shift)  R:Auto  F3:Roll"");

    // Warning banner for Exceed limits
    if (show_limit_warn)
    {
        draw_set_color(global.mod_exceed_limits ? c_red : c_orange);
        draw_text(bx + 12, by + 221, ""WARNING: No size limits! May break game."");
    }

    // Restore game draw state
    draw_set_alpha(prev_alpha);
    draw_set_color(prev_color);
    draw_set_halign(prev_halign);
    draw_set_valign(prev_valign);
}
// ================= END MOD: Partner Customizer =================";

// 5. Patch Create_0 strictly from bottom to top so injected mod code
//    never collides with or shifts any original anchor regex.
string patchedCreate = createText;
string err;

// Locate the rare_chance block first on the unmodified Create_0
string rareCondPattern = @"^[ \t]*if\s*\(\s*\(\s*rare_chance\s*==\s*0\s*\|\|\s*rare_guarantee\s*>\s*10\s*\)[^\n]*\)";
Match rareCondMatch = Regex.Match(patchedCreate, rareCondPattern, RegexOptions.Multiline);
if (!rareCondMatch.Success)
{
    AbortWithAnchorError("Anchor not found: rare_chance condition inside func_randomize_top()");
    return;
}
int rareBlockStart = rareCondMatch.Index;

// Anchor 6 (bottom): startup custom character roll
patchedCreate = ReplaceSingleAnchor(
    patchedCreate,
    @"^[ \t]*var\s+custom_chance\s*=\s*irandom\(\s*3\s*\)\s*;",
    "        var custom_chance = irandom(3);\n" +
    "        if (global.mod_custom_roll == 0) custom_chance = 1;\n" +
    "        else if (global.mod_custom_roll == 1) custom_chance = 0;",
    "var custom_chance = irandom(3);",
    out err
);
if (err != null) { AbortWithAnchorError(err); return; }

// Anchor 7: guard pill effect size clamps so Exceed limits persists
string pillClampPattern =
    @"^[ \t]*top_penis_length\s*=\s*median\(\s*0\.70?\s*,\s*top_penis_length\s*,\s*1\.50?\s*\)\s*;\s*\n" +
    @"[ \t]*top_penis_width\s*=\s*median\(\s*0\.70?\s*,\s*top_penis_width\s*,\s*1\.50?\s*\)\s*;\s*\n" +
    @"[ \t]*ball_size\s*=\s*median\(\s*0\.70?\s*,\s*ball_size\s*,\s*1\.50?\s*\)\s*;\s*\n" +
    @"[ \t]*top_boob_size\s*=\s*median\(\s*0\.70?\s*,\s*top_boob_size\s*,\s*1\.40?\s*\)\s*;\s*\n" +
    @"[ \t]*top_ass_size\s*=\s*median\(\s*0\.70?\s*,\s*top_ass_size\s*,\s*1\.40?\s*\)\s*;";

patchedCreate = ReplaceSingleAnchor(
    patchedCreate,
    pillClampPattern,
    "    // Respect Exceed limits so pill effects do not clamp custom sizes back\n" +
    "    if (!global.mod_exceed_limits)\n" +
    "    {\n" +
    "        top_penis_length = median(0.7, top_penis_length, 1.5);\n" +
    "        top_penis_width = median(0.7, top_penis_width, 1.5);\n" +
    "        ball_size = median(0.7, ball_size, 1.5);\n" +
    "        top_boob_size = median(0.7, top_boob_size, 1.4);\n" +
    "        top_ass_size = median(0.7, top_ass_size, 1.4);\n" +
    "    }",
    "func_set_pill_effect median() clamps",
    out err
);
if (err != null) { AbortWithAnchorError(err); return; }

// Anchor 5: intro line chance inside func_randomize_top()
patchedCreate = ReplaceSingleAnchor(
    patchedCreate,
    @"^[ \t]*var\s+intro_chance\s*=\s*irandom\(\s*3\s*\)\s*;",
    "    var intro_chance = irandom(3);\n" +
    "    if (global.mod_intro_mode == 0) intro_chance = 1;\n" +
    "    else if (global.mod_intro_mode == 1) intro_chance = 0;",
    "var intro_chance = irandom(3);",
    out err
);
if (err != null) { AbortWithAnchorError(err); return; }

// Anchor 4: apply all manual overrides right before base_* copy in func_randomize_top()
patchedCreate = ReplaceSingleAnchor(
    patchedCreate,
    @"^[ \t]*base_ass_size\s*=\s*top_ass_size\s*;",
    modOverridesGml + "    base_ass_size = top_ass_size;",
    "base_ass_size = top_ass_size;",
    out err
);
if (err != null) { AbortWithAnchorError(err); return; }

// Anchor 3c: apply forced rare sprite (or preserve room-weighted roll) and free rare_list
patchedCreate = ReplaceSingleAnchor(
    patchedCreate,
    @"^[ \t]*top_sprite\s*=\s*ds_list_find_value\(\s*rare_list\s*,\s*irandom\(\s*ds_list_size\(\s*rare_list\s*\)\s*-\s*1\s*\)\s*\)\s*;",
    "        if (forced_rare_sprite != -1)\n" +
    "            top_sprite = forced_rare_sprite;\n" +
    "        else\n" +
    "            top_sprite = ds_list_find_value(rare_list, irandom(ds_list_size(rare_list) - 1));\n" +
    "        ds_list_destroy(rare_list);",
    "top_sprite rare_list roll",
    out err,
    rareBlockStart,
    2500
);
if (err != null) { AbortWithAnchorError(err); return; }

// Anchor 3b: mute rare sound when manually forcing a rare archetype
patchedCreate = ReplaceSingleAnchor(
    patchedCreate,
    @"^[ \t]*audio_play_sound\(\s*sndRare\s*,\s*0\s*,\s*0\s*\)\s*;",
    "        if (global.mod_rare_mode == 0)\n" +
    "            audio_play_sound(sndRare, 0, 0);",
    "audio_play_sound(sndRare, 0, 0);",
    out err,
    rareBlockStart,
    1200
);
if (err != null) { AbortWithAnchorError(err); return; }

// Anchor 3a: replace rare trigger condition (keeps room weights untouched inside the block)
patchedCreate = ReplaceSingleAnchor(
    patchedCreate,
    rareCondPattern,
    "    // Determine rare roll or forced rare archetype\n" +
    "    var do_rare = false;\n" +
    "    var forced_rare_sprite = -1;\n" +
    "    if (global.mod_sel_body == -1)\n" +
    "    {\n" +
    "        if (global.mod_rare_mode == 0)\n" +
    "            do_rare = ((rare_chance == 0 || rare_guarantee > 10) && tutorial == false && title == false);\n" +
    "        else if (global.mod_rare_mode == 2)\n" +
    "            do_rare = true;\n" +
    "        else if (global.mod_rare_mode >= 3)\n" +
    "        {\n" +
    "            do_rare = true;\n" +
    "            forced_rare_sprite = global.mod_rare_sprites[clamp(global.mod_rare_mode - 3, 0, array_length(global.mod_rare_sprites) - 1)];\n" +
    "        }\n" +
    "    }\n\n" +
    "    if (do_rare)",
    "rare_chance condition",
    out err
);
if (err != null) { AbortWithAnchorError(err); return; }

// Anchor 2: override top_sprite pick inside func_randomize_top()
patchedCreate = ReplaceSingleAnchor(
    patchedCreate,
    @"^[ \t]*top_sprite\s*=\s*ds_list_find_value\(\s*random_body_normal\s*,\s*irandom\(\s*ds_list_size\(\s*random_body_normal\s*\)\s*-\s*1\s*\)\s*\)\s*;",
    "    top_sprite = (global.mod_sel_body == -1)\n" +
    "        ? ds_list_find_value(random_body_normal, irandom(ds_list_size(random_body_normal) - 1))\n" +
    "        : global.mod_list_body[clamp(global.mod_sel_body, 0, array_length(global.mod_list_body) - 1)];",
    "top_sprite random_body_normal roll",
    out err
);
if (err != null) { AbortWithAnchorError(err); return; }

// Anchor 1 (last): initialize globals and helper functions right after web_seed
patchedCreate = ReplaceSingleAnchor(
    patchedCreate,
    @"^[ \t]*web_seed\s*=\s*current_second\s*;",
    "web_seed = current_second;\n\n" + modInitGml,
    "web_seed = current_second;",
    out err
);
if (err != null) { AbortWithAnchorError(err); return; }

// 6. Patch Draw_0 (insert before trailing top-level enum block if present, else append)
string patchedDraw;
bool endsWithExit = false;
Match enumMatch = Regex.Match(drawText, @"^enum\s+\w+", RegexOptions.Multiline);
if (enumMatch.Success)
{
    string beforeEnum = drawText.Substring(0, enumMatch.Index).TrimEnd();
    endsWithExit = beforeEnum.EndsWith("exit;");
    patchedDraw = beforeEnum + "\n\n" + modDrawGml + "\n\n" + drawText.Substring(enumMatch.Index);
}
else
{
    string trimmedDraw = drawText.TrimEnd();
    endsWithExit = trimmedDraw.EndsWith("exit;");
    patchedDraw = trimmedDraw + "\n\n" + modDrawGml + "\n";
}

// 7. Create backup copy data.win.bak (never overwrites an existing backup)
string backupStatus = "Backup skipped (file path unavailable).";
if (!string.IsNullOrEmpty(FilePath) && File.Exists(FilePath))
{
    string backupPath = FilePath + ".bak";
    try
    {
        if (!File.Exists(backupPath))
        {
            File.Copy(FilePath, backupPath, false);
            backupStatus = "Backup created: " + Path.GetFileName(backupPath);
        }
        else
        {
            backupStatus = "Existing backup preserved: " + Path.GetFileName(backupPath);
        }
    }
    catch (Exception ex)
    {
        backupStatus = "WARNING: Could not create backup (" + ex.Message + "). Make a manual copy before saving!";
    }
}

// 8. Recompile and queue changes into data.win via UMT CodeImportGroup
try
{
    CodeImportGroup importGroup = new CodeImportGroup(Data);
    importGroup.QueueReplace(CreateCodeName, patchedCreate);
    importGroup.QueueReplace(DrawCodeName, patchedDraw);
    importGroup.Import();
}
catch (Exception ex)
{
    ScriptError(
        "GML compilation failed - changes were NOT saved to disk.\n\n" +
        ex.Message
    );
    return;
}

// 9. Done
string extraNote = "";
if (!hasBody7 || !hasPortrait7)
    extraNote += "\nNote: optional sprite 7 not found and was skipped safely.";
if (endsWithExit)
    extraNote += "\nWarning: Draw_0 ends with 'exit;'. If Tab does not open the menu, move the mod block right above the top-level exit statement.";

ScriptMessage(
    "Partner Customizer Mod v1.0 installed successfully!\n\n" +
    backupStatus + "\n\n" +
    "Next steps:\n" +
    "1. Click File -> Save to write changes to data.win.\n" +
    "2. Launch Wife's Bedroom and press Tab to open the menu.\n" +
    "Controls: Q/E = tabs, Arrows (+Shift) = edit, R = Auto, F3 = Roll." +
    extraNote
);

void AbortWithAnchorError(string details)
{
    ScriptError(
        "Patch aborted - data.win was NOT modified.\n\n" +
        details + "\n\n" +
        "This usually happens after a game update changed oFutaMatingPress_Create_0."
    );
}
