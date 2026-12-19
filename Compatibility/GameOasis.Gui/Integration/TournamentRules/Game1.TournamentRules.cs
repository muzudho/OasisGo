namespace KifuwarabeGo2026.GameOasis.Gui;
using System;
using System.Linq;
using global::GameOasis.Shared.TournamentRules;
using global::GameOasis.Shared.Gui.TournamentRules;
using OasisGo.TournamentRules;
using KifuwarabeGo2026.GameOasis.Gui.Application;

public partial class Game1
{
    private TournamentRuleController? _tournamentRuleSelector;
    private void OpenGoTournamentRuleSelector()
    {
        var previousId=_session.CurrentTournamentRules.Id;
        var changed=false;
        var catalog=new GoTournamentRuleCatalog(
            ()=>Application.Local.Resting.TournamentRule.TournamentRulesCatalog.LoadFromDefaultLocation().Rules,
            rules=>
            {
                var previous=ApplicationSettings.Current.TournamentRules;
                try { ApplicationSettings.SaveTournamentRules(rules);changed=true; }
                catch { ApplicationSettings.Current.TournamentRules=previous;throw; }
            },ApplicationSettings.FilePath);
        void Finish(string? selectedId)
        {
            if(changed || selectedId is not null)
            {
                var rules=ApplicationSettings.Current.TournamentRules;
                _session.SetTournamentRules(rules);
                var index=rules.FindIndex(rule=>rule.Id==(selectedId ?? previousId));
                _session.SelectTournamentRules(Math.Max(0,index));
            }
            _tournamentRuleSelector=null;
        }
        var controller=new TournamentRuleController(new TournamentRuleSession(catalog,previousId));
        controller.Accepted+=entry=>Finish(entry.Id);
        controller.Closed+=()=>Finish(null);
        controller.StorageRequested+=OpenTournamentRulesSettingsFile;
        _tournamentRuleSelector=controller;
    }
}
