using System.Collections.Frozen;
using System.Text;

namespace AllToBraille.Core.Braille;

/// <summary>Joins and separates Latin letters and their accents.</summary>
/// <remarks>
/// <see cref="string.Normalize()"/> depends on the ICU library in Linux and does nothing without it, so an ñ written as
/// an n and its tilde would lose the tilde. This table gives the same result in every system.
/// </remarks>
internal static class LatinAccents
{
    // For each accent, pairs of a letter and the same letter with the accent.
    private static readonly Dictionary<char, string> Pairs = new()
    {
        ['\u0300'] = "AÀEÈIÌOÒUÙaàeèiìoòuùÜǛüǜNǸnǹĒḔēḕŌṐōṑWẀwẁÂẦâầĂẰăằÊỀêềÔỒôồƠỜơờƯỪưừYỲyỳ",
        ['\u0301'] = "AÁEÉIÍOÓUÚYÝaáeéiíoóuúyýCĆcćLĹlĺNŃnńRŔrŕSŚsśZŹzźÜǗüǘGǴgǵÅǺåǻÆǼæǽØǾøǿÇḈçḉĒḖēḗÏḮïḯKḰkḱMḾmḿÕṌõṍŌṒōṓPṔpṕŨṸũṹWẂwẃÂẤâấĂẮăắÊẾêếÔỐôốƠỚơớƯỨưứ",
        ['\u0302'] = "AÂEÊIÎOÔUÛaâeêiîoôuûCĈcĉGĜgĝHĤhĥJĴjĵSŜsŝWŴwŵYŶyŷZẐzẑẠẬạậẸỆẹệỌỘọộ",
        ['\u0303'] = "AÃNÑOÕaãnñoõIĨiĩUŨuũVṼvṽÂẪâẫĂẴăẵEẼeẽÊỄêễÔỖôỗƠỠơỡƯỮưữYỸyỹ",
        ['\u0308'] = "AÄEËIÏOÖUÜaäeëiïoöuüyÿYŸHḦhḧÕṎõṏŪṺūṻWẄwẅXẌxẍtẗ",
        ['\u030A'] = "AÅaåUŮuůwẘyẙ",
        ['\u0327'] = "CÇcçGĢgģKĶkķLĻlļNŅnņRŖrŗSŞsşTŢtţEȨeȩDḐdḑHḨhḩ",
        ['\u0304'] = "AĀaāEĒeēIĪiīOŌoōUŪuūÜǕüǖÄǞäǟȦǠȧǡÆǢæǣǪǬǫǭÖȪöȫÕȬõȭȮȰȯȱYȲyȳGḠgḡḶḸḷḹṚṜṛṝ",
        ['\u0306'] = "AĂaăEĔeĕGĞgğIĬiĭOŎoŏUŬuŭȨḜȩḝẠẶạặ",
        ['\u0328'] = "AĄaąEĘeęIĮiįUŲuųOǪoǫ",
        ['\u0307'] = "CĊcċEĖeėGĠgġIİZŻzżAȦaȧOȮoȯBḂbḃDḊdḋFḞfḟHḢhḣMṀmṁNṄnṅPṖpṗRṘrṙSṠsṡŚṤśṥŠṦšṧṢṨṣṩTṪtṫWẆwẇXẊxẋYẎyẏſẛ",
        ['\u030C'] = "CČcčDĎdďEĚeěLĽlľNŇnňRŘrřSŠsšTŤtťZŽzžAǍaǎIǏiǐOǑoǒUǓuǔÜǙüǚGǦgǧKǨkǩƷǮʒǯjǰHȞhȟ",
        ['\u030B'] = "OŐoőUŰuű",
        ['\u031B'] = "OƠoơUƯuư",
        ['\u030F'] = "AȀaȁEȄeȅIȈiȉOȌoȍRȐrȑUȔuȕ",
        ['\u0311'] = "AȂaȃEȆeȇIȊiȋOȎoȏRȒrȓUȖuȗ",
        ['\u0326'] = "SȘsșTȚtț",
        ['\u0325'] = "AḀaḁ",
        ['\u0323'] = "BḄbḅDḌdḍHḤhḥKḲkḳLḶlḷMṂmṃNṆnṇRṚrṛSṢsṣTṬtṭVṾvṿWẈwẉZẒzẓAẠaạEẸeẹIỊiịOỌoọƠỢơợUỤuụƯỰưựYỴyỵ",
        ['\u0331'] = "BḆbḇDḎdḏKḴkḵLḺlḻNṈnṉRṞrṟTṮtṯZẔzẕhẖ",
        ['\u032D'] = "DḒdḓEḘeḙLḼlḽNṊnṋTṰtṱUṶuṷ",
        ['\u0330'] = "EḚeḛIḬiḭUṴuṵ",
        ['\u032E'] = "HḪhḫ",
        ['\u0324'] = "UṲuṳ",
        ['\u0309'] = "AẢaảÂẨâẩĂẲăẳEẺeẻÊỂêểIỈiỉOỎoỏÔỔôổƠỞơởUỦuủƯỬưửYỶyỷ"
    };

    private static readonly FrozenDictionary<(char Letter, char Accent), char> Joined = Pairs
        .SelectMany(static accent => accent.Value.Chunk(2).Select(pair => ((pair[0], accent.Key), pair[1])))
        .ToFrozenDictionary(static pair => pair.Item1, static pair => pair.Item2);

    private static readonly FrozenDictionary<char, (char Letter, char Accent)> Separated =
        Joined.ToFrozenDictionary(static pair => pair.Value, static pair => pair.Key);

    /// <summary>Joins each accent to the letter before it, if there is such a letter.</summary>
    internal static string Join(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (var value in text)
        {
            if (result.Length > 0 && Joined.TryGetValue((result[^1], value), out var letter))
                result[^1] = letter;
            else
                result.Append(value);
        }

        return result.ToString();
    }

    /// <summary>Separates the last accent of a letter.</summary>
    /// <returns><see langword="false"/> if the letter has no accent.</returns>
    internal static bool TrySeparate(char value, out char letter, out char accent)
    {
        var isSeparated = Separated.TryGetValue(value, out var parts);
        (letter, accent) = isSeparated ? parts : (value, '\0');
        return isSeparated;
    }
}
