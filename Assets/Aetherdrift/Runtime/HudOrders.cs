using System.Collections.Generic;
using System.Linq;
using Aetherdrift.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aetherdrift
{
    /// <summary>What can be done, and what is known about where. Everything here is drawn from the rules' own offers.</summary>
    public sealed partial class HudController
    {
        /// <summary>One thing can be open at a time over the usual buttons.</summary>
        enum List { None, Harvest, Refit, Send, SendTo }
        List open; string sending = "";
        Cells contactCells, actionCells, specialCells, pickCells, choiceCells;

        /// <summary>Set while an order is carried out, if the story gave it a sound of its own.</summary>
        bool cued;
        void OnCued(string id) => cued = true;

        void OnPicked(string id) { open = List.None; whyNot = ""; AudioDirector.Sfx("ui_select"); }
        void CloseList() { open = open == List.SendTo ? List.Send : List.None; whyNot = ""; AudioDirector.Sfx("ui_tap"); Refresh(); }

        void Toggle(List list)
        {
            if (list == List.Refit && !Game.Refits.Any()) return;
            if (list != List.Harvest && Selected != "") Root.Select(null);
            open = open == list ? List.None : list; whyNot = ""; AudioDirector.Sfx("ui_tap"); Refresh();
        }

        /// <summary>Every order ends here, so each one makes exactly one sound: the story's, or its own.</summary>
        void Give(Offer o)
        {
            whyNot = ""; cued = false;
            if (o.Blocked != null || !Game.Do(o)) { Refuse(o.Blocked); return; }
            if (!cued) AudioDirector.Sfx(SoundOf(o.Id));
            if (o.Id != "refit") open = List.None;
            Refresh();
        }

        static string SoundOf(string id) => id switch
        {
            "scan" => "scan_ping", "quiet" => "harvest_quiet", "hot" => "harvest_hot", "trade" => "trade", "drift" => "drift", "post" => "post_deploy", "refit" => "refit", "end" => "turn_end",
            "beacon" => "post_deploy", "scrap" => "harvest_quiet", "mend" => "refit", "stoke" => "harvest_hot", "call" => "scan_ping", "open" => "module_lock", "set" => "post_deploy",
            "visit" => "drift", "creep" => "drift", "hurry" => "drift", "slip" => "drift", "run" => "drift", "wake" => "lamp_click", "muffle" => "module_lock", _ => "ui_tap"
        };

        /// <summary>A finger cannot hover, so a refused press says why, in words, where the player is looking.</summary>
        void Refuse(string why)
        {
            AudioDirector.Sfx("ui_blocked");
            whyNot = why ?? ""; whyUntil = Clock + 3f;
            Refresh();
        }

        void EndTurn() { open = List.None; Give(Game.Offers("").First(o => o.Id == "end")); }

        // ---- Words ---------------------------------------------------------

        static string Units(int n, string one) => n + " " + one + (n == 1 || one == "alloy" ? "" : "s");
        string Short(string nodeId) => Game.Node(nodeId) is { } n ? string.IsNullOrEmpty(n.ShortName) ? n.DisplayName : n.ShortName : "";
        string The(string nodeId) => "the " + Short(nodeId);
        static string Signed(float n) { int i = Mathf.RoundToInt(n); return i < 0 ? $"−{-i}" : $"+{i}"; }
        static string Capital(string t) => string.IsNullOrEmpty(t) ? t : char.ToUpperInvariant(t[0]) + t.Substring(1);

        /// <summary>The warning line. It says how sure the crew is, and what it will cost.</summary>
        string SweepText()
        {
            int eta = Game.SweepEta;
            if (eta < 0 || !Live) return "";
            int ping = Mathf.RoundToInt(Game.PingForecast); string cost = Game.Hidden ? "" : ping > 0 ? $" At least +{ping} signature." : " Your decoy will draw it.";
            if (Game.Finale is GhostChapter) return eta == 0 ? "A probe is here. Do not reach 100." : "The hum will bring a probe next turn.";
            if (Game.Finale is BrokerChapter) return eta == 0 ? "The sweep is walking through the mesh." : "The sweep begins next turn.";
            if (Game.Finale != null) return eta == 0 ? "A sweep is here." : "";
            if (Game.Walk is { } walk)
            {
                if (eta == 0) return "The probe is here. Noise carries further.";
                var chance = walk.ChanceOf(Game.State.LocationId);
                return (chance == Chance.Certain ? "The probe comes here next turn." : chance == Chance.Likely ? "The probe will likely come here next turn." : "The probe may come here next turn.") + cost;
            }
            if (Game.Shadow is { } shadow)
            {
                // Roe says where the shadow will be by then.
                return eta == 0 ? Game.Hidden ? "Sweep. The shadow hides you." : "Sweep, and you are in the light." : eta == 1 ? "Sweep next turn." : $"Sweep in {eta} turns.";
            }
            return eta == 0 ? "Sweep. Noise carries further this turn." : (eta == 1 ? "Sweep next turn." : "Sweep in two turns.") + cost;
        }

        /// <summary>What this chapter's own rule is doing, in one or two plain sentences.</summary>
        string StatusText()
        {
            var parts = new List<string>();
            if (Game.Walk is { } walk)
            {
                // Once it threatens the ship the line above says so, and the contact names show where it is.
                if (Game.SweepEta < 0) parts.Add(walk.Place != "" ? $"The probe is at {The(walk.Place)}. " + (walk.StepsLeft <= 0 ? "It leaves next turn." : "It goes on to the loudest place nearby.")
                    : walk.Arriving != "" ? $"A probe reaches {The(walk.Arriving)} next turn." : walk.FirstTurn > 0 ? $"The first probe comes on turn {walk.FirstTurn}." : "No probe in the Drift. The next goes where it is loudest.");
            }
            if (Game.Refinery is { } r && r.Anchored)
                parts.Add(r.Lost ? "The refinery is gone." : $"Refinery: {r.Isotopes} isotopes, {r.Alloy} alloy aboard. " + (r.Running ? RiskText(r.Risk) : "Cold and quiet."));
            if (Game.Shadow is { } shadow) parts.Add($"Shadow: {Short(shadow.Place)}, then {Short(shadow.NextPlace)}.");
            if (Game.Records is { } rec) parts.Add($"Walls:\u00a0{rec.Read}\u00a0of\u00a0{rec.Total}.");
            switch (Game.Finale)
            {
                case GhostChapter g:
                    parts.Add(g.ProgressText + $". Lantern hum {g.Hum} of {g.HumLimit}: at {g.HumLimit} a probe comes.");
                    if (g.DecksAwake >= g.Decks) parts.Add("Hold signature 0.");
                    break;
                case ApexChapter a:
                    parts.Add(a.ProgressText + (a.LanternLit && a.Charge < a.ChargeNeeded ? $", −{a.NextPressure} next turn. It charges only at signature 100." : "."));
                    break;
                case BrokerChapter m:
                    parts.Add(m.ProgressText + ".");
                    if (m.PeoplesJoined > 0 && m.NextPoints.Count > 0 && !(Game.Orders ?? "").StartsWith("Next,")) parts.Add($"Swept next: {string.Join(" and ", m.NextPoints.Select(p => m.Points[p]))}. " + (m.OpenPoints.Count == 0 ? "Held." : m.OpenPoints.Count == m.NextPoints.Count ? "No rested ship there." : $"No rested ship at {m.Points[m.OpenPoints[0]]}."));
                    break;
                case JudasChapter j:
                    parts.Add(j.ProgressText + ".");
                    if (j.Victim != "") parts.Add(j.HeartSetDown ? $"{Mathf.Max(0, j.SafeDistance - j.Distance)} more to be clear." : j.Distance > 0 ? $"{j.Distance} to go." : "You are alongside.");
                    break;
            }
            return string.Join(" ", parts);
        }

        static string RiskText(Chance c) => c switch { Chance.Certain => "The probe goes there next.", Chance.Likely => "The probe will likely go there next.", Chance.Even => "The probe may go there next.", Chance.Unlikely => "The probe is unlikely to go there next.", _ => "No probe near it." };

        /// <summary>A word or two under a contact's name: what matters there this turn.</summary>
        string MarkOf(string id, out bool searched)
        {
            searched = false;
            if (Game.Walk is { } walk)
            {
                if (walk.Place == id) { searched = true; return "Probe here"; }
                if (walk.Arriving == id) return "Probe next";
                switch (walk.ChanceOf(id)) { case Chance.Certain: return "Probe next"; case Chance.Likely: return "Probe likely"; case Chance.Even: return "Probe may"; case Chance.Unlikely: return "Unlikely"; }
            }
            if (Game.Shadow is { } shadow && Game.Node(id) is { } n)
            {
                if (shadow.Place == id) return "In shadow";
                if (shadow.NextPlace == id) return "Shadow next";
                if (Game.Records is { } rec && rec.IsWall(id)) return rec.ActionsLeft(id) == 0 ? "Wall read" : "A wall";
            }
            var people = Game.Finale?.PeoplesHere.FirstOrDefault(p => p.NodeId == id);
            if (people != null && Game.Finale is BrokerChapter mesh) return mesh.HasJoined(people.Faction) ? "Joined" : mesh.PriceOf(people.Faction) == null ? "Will not" : "Not asked";
            if (people != null && Game.Finale is JudasChapter judas) return judas.Victim == people.Faction ? "Chosen" : "";
            return "";
        }

        string InfoOf(SectorNodeDef node)
        {
            var s = Game.State; var b = Game.Balance; var ns = Game.NodeStateOf(node.Id); bool here = s.LocationId == node.Id, boat = node.Type == SectorType.Lifeboat, own = Game.Chapter.OwnOrdersOnly;
            // What the place is matters until she lies there. After that, what it still holds does.
            var t = new List<string> { here && ns.Scanned && !own && Game.Chapter.Number > 1 ? "" : boat && !Game.HasFlag(Flags.Answered) && Game.PendingEvent == null && Game.Chapter.Number == 1 ? "Still calling, in the clear. Louder than before." : node.Description };
            if (ns.Scanned && node.Reserves > 0) t.Add($"{ns.Remaining} alloy left.");
            if (!boat && !here && !own && string.IsNullOrEmpty(node.NoAnchor)) t.Add($"{Mathf.RoundToInt(Game.CoverAt(node.Id) * 100)}% cover.");
            if (here && ns.Scanned && node.IsotopeYield + node.AlloyYield > 0) t.Add($"Anchored here: +{b.AnchoredYieldBonus} a harvest.");
            if (Game.Walk != null && Game.LoudnessOf(node.Id) is var loud && loud > 0) t.Add($"The probe hears it as {Mathf.RoundToInt(loud)}.");
            if (Game.Records is { } rec && rec.IsWall(node.Id) && rec.ActionsLeft(node.Id) > 0 && !here) t.Add($"The wall takes {Units(rec.ActionsLeft(node.Id), "action")} to read, alongside.");
            if (Game.HasPost(node.Id)) t.Add("Your post is listening.");
            else if (Game.Chapter.Number == 1 && ns.Scanned && here && !own && !Game.Nodes.Any(n => Game.HasPost(n.Id)) && string.IsNullOrEmpty(node.NoAnchor)) t.Add("A listening post here would hear sweeps a turn sooner.");
            if (Game.Shadow != null && here && Game.State.Outcome == Outcome.None) t.Add(Game.Hidden ? "In shadow: nothing hears you." : "In the light: more yield, more heat.");
            return string.Join(" ", t.Where(x => !string.IsNullOrEmpty(x)));
        }

        // ---- Buttons -------------------------------------------------------

        static readonly HashSet<string> Usual = new HashSet<string> { "scan", "quiet", "hot", "trade", "drift", "post", "refit", "end" };

        /// <summary>Only what could be done here and now gets a button. The rest would be dead weight on a small screen.</summary>
        bool Worth(Offer o)
        {
            if (o.Allowed) return true;
            if (o.UsesAction && Game.State.ActionsLeft <= 0 || Game.PendingEvent != null) return false;
            if (!Usual.Contains(o.Id)) return !(o.Id == "bank" || o.Id == "stop" || o.Id == "fire") || o.Blocked.StartsWith("Needs") || Game.Finale != null;
            return o.Blocked.StartsWith("Needs");
        }

        Cells.Cell Usually(Offer o)
        {
            var b = Game.Balance;
            var c = new Cells.Cell { Key = o.Id, Blocked = o.Blocked, Deadly = o.Deadly, Tip = o.Label + ". " + o.Hint, Act = () => Give(o) };
            (c.Name, c.Detail) = o.Id switch
            {
                "scan" => ("Scan", Game.FreeScan ? "free" : Units(b.ScanIsotopeCost, "isotope")),
                "quiet" => ($"Quiet, +{Game.HarvestAmount(o.Target, HarvestMode.Quiet)}", "signature " + Signed(Game.HarvestNoise(o.Target, HarvestMode.Quiet))),
                "hot" => ($"Hot, +{Game.HarvestAmount(o.Target, HarvestMode.Hot)}", "signature " + Signed(Game.HarvestNoise(o.Target, HarvestMode.Hot))),
                "trade" => ("Trade", Units(Game.TradeCostAt(o.Target), "alloy")),
                "drift" => ("Drift", Units(Game.DriftCost, "isotope")),
                _ => (root.ClassListContains("wide") ? "Listening post" : "Listen", Units(b.PostAlloyCost, "alloy"))
            };
            if (o.Id == "post") c.Tip = "Leave a listening post. Warns of a sweep one turn sooner. Dulls the ping while you anchor beside it. A little louder every turn.";
            return c;
        }

        void RefreshOrders()
        {
            var s = Game.State; var node = Game.Node(Selected);
            if (node != null && open != List.Harvest) open = List.None;
            // Contacts. Where no place can be worked, only the ones with something to ask of them.
            var shown = Game.Nodes.Where(n => Game.IsPresent(n.Id) && (!Game.Chapter.OwnOrdersOnly || Game.Finale != null && Game.Finale.PeoplesHere.Any(p => p.NodeId == n.Id) && (Game.Finale is BrokerChapter || Game.Finale is JudasChapter))).ToList();
            bool marks = Game.Walk != null || Game.Shadow != null || Game.Chapter.OwnOrdersOnly; var searched = new HashSet<string>();
            contactCells.Set(shown.Select(n =>
            {
                string id = n.Id, mark = MarkOf(id, out bool red); if (red) searched.Add(id);
                return new Cells.Cell { Key = id, Name = Short(id), Detail = mark != "" ? mark : marks ? " " : null, Tip = n.DisplayName, Act = () => Root.Select(Selected == id ? null : id) };
            }).ToList());
            foreach (var n in shown)
            {
                var b = contactCells[n.Id];
                if (b.childCount == 0) { var gem = new VisualElement { pickingMode = PickingMode.Ignore }; gem.AddToClassList("here"); b.Add(gem); }
                b.EnableInClassList("selected", n.Id == Selected); b.EnableInClassList("anchored", n.Id == s.LocationId); b.EnableInClassList("searched", searched.Contains(n.Id));
            }
            contacts.EnableInClassList("many", shown.Sum(n => Short(n.Id).Length) > 32);
            Show(contacts, shown.Count > 0 && (open == List.None || node != null));

            var offers = Game.Offers(node == null ? "" : node.Id); var end = Game.Offers("").First(o => o.Id == "end");
            var row = new List<Cells.Cell>(); var own = new List<Cells.Cell>(); var pick = new List<Cells.Cell>();
            string title = null;
            if (open == List.Harvest && (node == null || offers.All(o => o.Id != "quiet" || o.Blocked != null))) open = List.None;
            if (open == List.Harvest)
            {
                row.Add(new Cells.Cell { Key = "back", Name = "Back", Tip = "Harvest later.", Act = CloseList });
                row.AddRange(offers.Where(o => o.Id == "quiet" || o.Id == "hot").Select(Usually));
            }
            else if (open == List.None && Live)
            {
                foreach (var o in offers.Where(Worth))
                {
                    if (o.Id == "end" || o.Id == "refit" || o.Id == "send" || o.Id == "hot") continue;
                    if (o.Id == "quiet") row.Add(new Cells.Cell { Key = "harvest", Name = "Harvest", Detail = "quiet or hot", Tip = "Run the refineries quiet or hot.", Blocked = o.Blocked, Act = () => { if (o.Blocked != null) Refuse(o.Blocked); else Toggle(List.Harvest); } });
                    else if (Usual.Contains(o.Id)) row.Add(Usually(o));
                    else own.Add(new Cells.Cell { Key = o.Target == "" || Game.Node(o.Target) != null ? o.Id : o.Id + "-" + o.Target, Name = o.Label, Detail = o.Hint, Blocked = o.Blocked, Deadly = o.Deadly, Tip = o.Hint, Act = () => Give(o) });
                }
                if (node == null && offers.Any(o => o.Id == "send" && o.Allowed)) own.Add(new Cells.Cell { Key = "send", Name = "Send a ship", Detail = "Keep a rested ship where the sweep goes next.", Act = () => Toggle(List.Send) });
                if (node == null && offers.Any(o => o.Id == "refit" && o.Allowed)) row.Add(new Cells.Cell { Key = "refit", Name = "Refit", Detail = "alloy only", Tip = "Fit a module. Costs alloy, not an action.", Act = () => Toggle(List.Refit) });
            }
            else if (open == List.Refit)
            {
                title = "Refit the Vesper";
                foreach (var m in Game.Refits)
                {
                    var o = offers.FirstOrDefault(x => x.Id == "refit" && x.Target == m.Id); bool fitted = Game.IsInstalled(m.Id);
                    pick.Add(new Cells.Cell { Key = "refit-" + m.Id, Name = m.DisplayName, Cost = fitted ? "Fitted" : $"{m.AlloyCost} alloy", Detail = m.Benefit + " " + m.Drawback, Deadly = o != null && o.Deadly, Tip = "", Act = () => { if (o != null) Give(o); else Refuse("That is fitted already."); } });
                }
            }
            else if (Game.Finale is BrokerChapter mesh)
            {
                if (open == List.Send)
                {
                    title = "Send which ship?";
                    foreach (var ship in mesh.Ships)
                    {
                        string id = ship.Id; bool can = offers.Any(o => o.Id == "send" && o.Target.StartsWith(id + ">") && o.Allowed);
                        string at = ship.Travel > 0 ? $"On the way to {mesh.Points[ship.Going]}, {Units(ship.Travel, "turn")}." : (ship.Point < 0 ? "At no point yet." : $"At {mesh.Points[ship.Point]}.") + (ship.Rest > 0 ? $" Rests {Units(ship.Rest, "turn")}." : " Rested.");
                        bool holds = mesh.NextPoints.Any(p => mesh.WillHold(ship, p));
                        pick.Add(new Cells.Cell { Key = "ship-" + id, Name = Capital(mesh.NameOf(id)), Cost = holds ? "Holds next turn" : "", Detail = at + (id == BrokerChapter.Vesper ? $" She holds only at signature {Mathf.RoundToInt(mesh.VesperLimit)} or less." : ""), Tip = "",
                            Act = () => { if (!can) { Refuse(offers.First(o => o.Id == "send" && o.Target.StartsWith(id + ">")).Blocked); return; } sending = id; open = List.SendTo; whyNot = ""; AudioDirector.Sfx("ui_tap"); Refresh(); } });
                    }
                }
                else
                {
                    title = $"Send {mesh.NameOf(sending)} where?";
                    foreach (var o in offers.Where(o => o.Id == "send" && o.Target.StartsWith(sending + ">")))
                    {
                        int p = int.Parse(o.Target.Substring(sending.Length + 1)); bool guarded = mesh.Ships.Any(x => x.Id != sending && mesh.WillHold(x, p));
                        pick.Add(new Cells.Cell { Key = $"send-{sending}-{p}", Name = Capital(mesh.Points[p]), Cost = Capital(((mesh.NextPoints.Contains(p) ? "Swept next" : mesh.PointsAfter.Contains(p) ? "Swept after" : "") + (guarded ? ", held" : "")).TrimStart(',', ' ')), Detail = o.Blocked ?? o.Hint, Deadly = o.Deadly, Tip = "", Act = () => Give(o) });
                    }
                }
            }
            else open = List.None;
            if (title != null)
            {
                row.Add(new Cells.Cell { Key = open == List.Refit ? "refit" : "back", Name = open == List.SendTo ? "Back" : "Close", Act = CloseList });
            }
            pickCells.Set(pick); specialCells.Set(own); actionCells.Set(row);
            foreach (var m in Game.Refits) if (pickCells["refit-" + m.Id] is { } line)
            {
                bool fitted = Game.IsInstalled(m.Id); string why = Game.WhyNotRefit(m.Id);
                line.EnableInClassList("fitted", fitted); line.EnableInClassList("blocked", why != null && !fitted);
            }
            Reveal(pickList, pick.Count > 0); Show(special, own.Count > 0);
            if (solid != null) Show(solid, pick.Count > 0);

            // End Turn: the change it makes, or what this chapter adds to it.
            string change = Game.Finale is JudasChapter && end.Hint.IndexOf("Suspicion") is var at0 && at0 >= 0 ? end.Hint.Substring(at0).TrimEnd('.').ToLowerInvariant() : (Mathf.RoundToInt(Game.EndTurnForecast) == 0 ? "signature stays" : "signature " + Signed(Game.EndTurnForecast));
            endTurn.text = "End turn\n<size=12>" + (end.Deadly ? "Loses the ship" : change) + "</size>";
            endTurn.EnableInClassList("deadly", end.Deadly);
            State(endTurn, end.Blocked, $"{end.Hint} Each action you do not use cools the hull by {Mathf.RoundToInt(Game.Balance.RestDecay)}.");

            // Words over the buttons.
            bool listed = title != null;
            if (node != null) { nodeName.text = node.DisplayName; nodeInfo.text = InfoOf(node); }
            else
            {
                nodeName.text = title ?? (Game.Chapter.OwnOrdersOnly ? own.Count + row.Count > 0 ? "What do you order?" : "Nothing more this turn." : string.IsNullOrEmpty(s.LocationId) ? "Choose a contact." : $"At {The(s.LocationId)}. Choose a contact.");
                nodeInfo.text = "";
            }
            // A place with nothing to press says why.
            if (node != null && own.Count + row.Count == 0 && s.ActionsLeft > 0 && Live && offers.FirstOrDefault(o => o.Blocked != null) is { } stuck) nodeInfo.text += " " + stuck.Blocked;
            if (whyNot != "") nodeInfo.text = whyNot;
            nodeInfo.EnableInClassList("why", whyNot != "");
            nodeName.EnableInClassList("prompt", node == null && !listed);
            hint.text = s.ActionsLeft == 0 ? "No actions left" : s.ActionsLeft == 1 ? "1 action left" : $"{s.ActionsLeft} actions left";
            // With a list open a refusal takes the place of the action count, so nothing moves under the finger.
            if (listed && whyNot != "") hint.text = whyNot;
            Reveal(nodeInfo, node != null && nodeInfo.text != "" || whyNot != "" && !listed);
        }
    }
}
