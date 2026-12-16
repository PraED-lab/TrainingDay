using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using IOPath = System.IO.Path;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Modding.Custom;

using Range = SemanticVersioning.Range;
using Version = SemanticVersioning.Version;
using SPTarkov.Server.Core.Helpers;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Services;
using SPTarkov.Server.Core.Utils;

namespace TrainingDay;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "praedlab.trainingday";
    public string Name { get; init; } = "Training Day";
    public string Author { get; init; } = "PraED-lab";
    public List<string> Contributors { get; init; } = new();
    public Version Version { get; init; } = new("1.1.27");
    public Range SptVersion { get; init; } = new("~4.1.0");
    public bool HasPrepatcher { get; init; } = false;
    public List<string> Incompatibilities { get; init; } = new();
    public Dictionary<string, Range> ModDependencies { get; init; } = new();
    public string Url { get; init; } = "https://github.com/PraED-lab";
    public string License { get; init; } = "MIT";
}
public record RewardRequest : IRequestData
{
    public int tier { get; set; }
    public string? label { get; set; }
    public int qty { get; set; } = 1;
    public string? tpl { get; set; }
    public string? lang { get; set; }
    public bool preview { get; set; }
    public string? head { get; set; }
}

// Range Day : le client demande une recompense, le serveur tire un objet du jeu dans le bon palier et l'envoie par message
[Injectable]
public class RangeDayRewards(ISptLogger<RangeDayRewards> logger, TemplateTable templates, SPTarkov.Server.Core.Helpers.Profile.HandbookHelper handbook, SPTarkov.Server.Core.Services.Commerce.MailSendService mail, JsonUtil json, SPTarkov.Server.Core.Helpers.Items.PresetHelper presets, SPTarkov.Server.Core.Services.Locales.LocaleService locales)
{
    static readonly double[] Lo = { 0, 3000, 15000, 40000, 120000, 450000 }, Hi = { 3000, 15000, 40000, 120000, 450000, 5000000 };
    static readonly string[] TierName = { "BASIQUE", "COMMUN", "PEU COMMUN", "RARE", "ÉPIQUE", "LÉGENDAIRE" };
    readonly Dictionary<int, Queue<MongoId>> recent = new();
    static readonly string[] TierEn = { "BASIC", "COMMON", "UNCOMMON", "RARE", "EPIC", "LEGENDARY" };
    static readonly string[] TauntsEn = {
        "you got what you deserve.", "even a blind Scav does better.", "the range filed a complaint.", "here's your prize, champ.",
        "the targets are still laughing at you.", "keep this, it's more useful than your gun.", "Ragman himself laughed.",
        "did your bullets go on vacation?", "this consolation prize is already too generous." };
    static readonly string[] Taunts = {
        "t'as eu ce que tu mérites.", "même un Scav aveugle fait mieux.", "le stand a porté plainte.", "voilà ta récompense, champion.",
        "les cibles se moquent encore de toi.", "c'est pas la taille du flingue qui compte… apparemment si.", "garde ça, ça te servira plus que ton arme.",
        "Ragman lui-même a ri.", "tes balles sont parties en vacances ?", "ce lot de consolation est déjà trop généreux." };
    readonly Random rng = new();
    List<MongoId>[]? pools;
    // grosses familles d'objets : on tire d'abord une famille, puis un objet -> un vrai melange (pas que des armes)
    static readonly (string id, string name, double w)[] Fam = {
        ("5422acb9af1c889c16000029", "arme", 0.6), ("5448fe124bdc2da5018b4567", "piece", 0.6), ("5448e54d4bdc2dcc718b4568", "equipement", 1.0),
        ("543be5664bdc2dd4348b4569", "medical", 1.0), ("543be6674bdc2df1348b4569", "nourriture", 1.0), ("5448eb774bdc2d0a728b4567", "troc", 1.2),
        ("543be5e94bdc2df1348b4568", "cle", 0.7), ("5485a8684bdc2da71d8b4567", "munitions", 0.8), ("5448ecbe4bdc2d60728b4568", "info", 0.7) };
    Dictionary<int, Dictionary<string, List<MongoId>>> famPools = new();
    string FamOf(SPTarkov.Server.Core.Models.Eft.Common.Tables.TemplateItem t) { var c = t; for (int g = 0; g < 10 && c != null; g++) { var pid = c.Parent.ToString(); foreach (var f in Fam) if (pid == f.id) return f.name; if (!templates.Items.TryGetValue(c.Parent, out c)) break; } return "autre"; }
    MongoId PickMixed(int tier)
    {
        var fp = famPools[tier]; var keys = fp.Keys.Where(k => fp[k].Count > 0).ToList();
        double tot = keys.Sum(k => Fam.FirstOrDefault(f => f.name == k).w is var w && w > 0 ? w : 0.8); double r = rng.NextDouble() * tot; string pick = keys[0];
        foreach (var k in keys) { var w = Fam.FirstOrDefault(f => f.name == k).w; if (w <= 0) w = 0.8; if ((r -= w) <= 0) { pick = k; break; } }
        var l = fp[pick]; return l[rng.Next(l.Count)];
    }

    Dictionary<string, string>? enLoc, frLoc; int banned;
    static string NameOf(Dictionary<string, string>? l, MongoId id) { if (l == null) return ""; string v; return l.TryGetValue(id.ToString() + " Name", out v) && v != null ? v : ""; }
    bool IsUnder(SPTarkov.Server.Core.Models.Eft.Common.Tables.TemplateItem t, string parent) { var c = t; for (int g = 0; g < 10 && c != null; g++) { if (c.Parent.ToString() == parent) return true; if (!templates.Items.TryGetValue(c.Parent, out c)) break; } return false; }
    void Build()
    {
        try { enLoc = locales.GetLocaleDb("en"); } catch { enLoc = null; } try { frLoc = locales.GetLocaleDb("fr"); } catch { frLoc = null; } banned = 0;
        pools = new List<MongoId>[6]; for (int i = 0; i < 6; i++) { pools[i] = new List<MongoId>(); famPools[i] = new Dictionary<string, List<MongoId>>(); }
        foreach (var kv in templates.Items)
        {
            var t = kv.Value; var p = t?.Properties;
            if (t == null || p == null || t.Type != "Item") continue;
            // tous les objets du jeu : armes (version complete du jeu), equipement, pieces... sauf objets de quete et boites de munitions vides
            if (p.QuestItem == true || (p.StackSlots != null && p.StackSlots.Any())) continue;
            bool weapon = false; { var c0 = t; for (int g = 0; g < 8 && c0 != null; g++) { if (c0.Parent.ToString() == "5422acb9af1c889c16000029") { weapon = true; break; } if (!templates.Items.TryGetValue(c0.Parent, out c0)) break; } }
            if (weapon && !presets.HasPreset(kv.Key)) continue;
            if (p.CanSellOnRagfair == false) continue;
            if (p.IsUndiscardable == true || p.DiscardingBlock == true) continue;   // pas d'objets qu'on ne peut pas jeter (passes, objets restaures...)
            // 0.1.163 : pas de medailles ni de petites plaques de cote (recompenses nulles)
            { string nEn = NameOf(enLoc, kv.Key), nFr = NameOf(frLoc, kv.Key); string a = (nEn + " | " + nFr).ToLowerInvariant();
              bool med = a.Contains("medal") || a.Contains("médaille") || a.Contains("medaille") || a.Contains("legacy");
              bool side = IsUnder(t, "644120aa86ffbe10ee032b6f") && (nEn.ToLowerInvariant().Contains("side") || nFr.ToLowerInvariant().Contains("latéra") || nFr.ToLowerInvariant().Contains("latera"));
              if (med || side) { if (banned++ < 200) logger.Info("[Training Day] : retire des recompenses (" + (med ? "medaille" : "plaque de cote") + ") : " + nEn + " / " + nFr); continue; } }
            // pas de conteneurs (Theta, THICC, Kappa...) : ca casse la progression
            bool box = false; var cur = t; for (int g = 0; g < 8 && cur != null; g++) { var pid = cur.Parent.ToString(); if (pid == "5795f317245977243854e041" || pid == "5448bf274bdc2dfc2f8b456a") { box = true; break; } if (!templates.Items.TryGetValue(cur.Parent, out cur)) break; }
            if (box) continue;
            double price; try { price = presets.HasPreset(kv.Key) ? presets.GetDefaultPresetOrItemPrice(kv.Key) : handbook.GetTemplatePrice(kv.Key); } catch { continue; }
            if (price <= 1) continue;
            for (int i = 0; i < 6; i++) if (price >= Lo[i] && price < Hi[i]) { pools[i].Add(kv.Key); var fn = FamOf(t); if (!famPools[i].TryGetValue(fn, out var fl)) famPools[i][fn] = fl = new List<MongoId>(); fl.Add(kv.Key); break; }
        }
        logger.Info("[Training Day] : " + banned + " objet(s) retire(s) (medailles, plaques de cote) ; objets par palier " + string.Join(" / ", pools.Select(x => x.Count)));
        for (int i = 0; i < 6; i++) logger.Info("[Training Day] : palier " + i + " -> " + string.Join(", ", famPools[i].Select(kv => kv.Key + " " + kv.Value.Count)));
    }

    public string Give(RewardRequest req, MongoId session)
    {
        try
        {
            if (pools == null) Build();
            int tier = Math.Clamp(req.tier, 0, 5);
            var pool = pools![tier]; if (pool.Count == 0) return "{\"ok\":false}";
            MongoId tpl;
            if (!string.IsNullOrEmpty(req.tpl) && MongoId.IsValidMongoId(req.tpl) && templates.Items.ContainsKey(new MongoId(req.tpl))) tpl = new MongoId(req.tpl);
            else
            {
                // pas le meme objet avant longtemps
                if (!recent.TryGetValue(tier, out var q)) recent[tier] = q = new Queue<MongoId>();
                tpl = PickMixed(tier);
                for (int t = 0; t < 12 && q.Contains(tpl); t++) tpl = PickMixed(tier);
                q.Enqueue(tpl); while (q.Count > Math.Min(40, pool.Count / 2)) q.Dequeue();
            }
            if (req.preview) return "{\"ok\":true,\"tpl\":\"" + tpl + "\"}";
            var items = new List<Item>();
            for (int n = 0; n < Math.Clamp(req.qty, 1, 5); n++)
            {
                // arme / equipement avec version complete : on envoie la version complete (nouveaux identifiants)
                var pr = presets.HasPreset(tpl) ? presets.GetDefaultPreset(tpl) : null;
                if (pr != null && pr.Items != null && pr.Items.Count > 0)
                {
                    var copy = json.Deserialize<List<Item>>(json.Serialize(pr.Items))!; var map = new Dictionary<string, MongoId>();
                    foreach (var it in copy) map[it.Id.ToString()] = new MongoId();
                    foreach (var it in copy) { it.Id = map[it.Id.ToString()]; if (it.ParentId != null && map.TryGetValue(it.ParentId, out var np)) it.ParentId = np.ToString(); }
                    var ids = new HashSet<string>(copy.Select(i => i.Id.ToString())); var root = copy.FirstOrDefault(i => i.ParentId == null || !ids.Contains(i.ParentId)) ?? copy[0]; root.ParentId = null; root.SlotId = null; root.Upd ??= new Upd(); root.Upd.StackObjectsCount = 1;
                    items.AddRange(copy);
                }
                else
                {
                    int cnt = 1; var tp = templates.Items.TryGetValue(tpl, out var tt) ? tt : null;
                    if (tp != null && FamOf(tp) == "munitions")
                    {   // 1.1.14 : de 1 a 30 balles selon le prix de la balle (la valeur du paquet reste dans la rarete)
                        double up = 1; try { up = Math.Max(1, handbook.GetTemplatePrice(tpl)); } catch { }
                        cnt = (int)Math.Clamp(Math.Round((Lo[tier] + Hi[tier]) / 2.0 / up), 1, Math.Min(30, tp.Properties?.StackMaxSize ?? 30));
                    }
                    items.Add(new Item { Id = new MongoId(), Template = tpl, Upd = new Upd { StackObjectsCount = cnt } });
                }
            }
            bool en = !string.IsNullOrEmpty(req.lang) && req.lang != "fr";
            string msg = (en ? "Training Day: reward " + TierEn[tier] : "Training Day : récompense " + TierName[tier]) + (string.IsNullOrEmpty(req.label) ? "" : " (" + req.label + ")");
            if (tier == 0) msg = "Training Day · " + (req.label ?? "") + (en ? ": " + TauntsEn[rng.Next(TauntsEn.Length)] : " : " + Taunts[rng.Next(Taunts.Length)]);
            if (!string.IsNullOrEmpty(req.head)) msg = req.head;   // 1.1.18 : message deja ecrit par le client dans la langue choisie
            mail.SendSystemMessageToPlayer(session, msg, items);
            logger.Info("[Training Day] : recompense " + TierName[tier] + " -> " + tpl);
            return "{\"ok\":true,\"tpl\":\"" + tpl + "\"}";
        }
        catch (Exception e) { logger.Error("[Training Day] : " + e.Message); return "{\"ok\":false}"; }
    }
}

[Injectable(TypePriority = OnLoadOrder.Routers)]
public class RangeDayRouter(JsonUtil jsonUtil, RangeDayRewards rewards) : StaticRouter(jsonUtil,
[
    new RouteAction<RewardRequest>("/trainingday/reward", async (url, info, sessionID, output, ct) => await new ValueTask<string>(rewards.Give(info, sessionID)))
]) { }
