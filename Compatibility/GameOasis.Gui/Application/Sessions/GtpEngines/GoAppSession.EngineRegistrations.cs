namespace KifuwarabeGo2026.GameOasis.Gui.Application;

using System.Collections.Generic;
using System.Linq;
using KifuwarabeGo2026.GameOasis.Application.Profiles;

public sealed partial class GoAppSession
{
    public IReadOnlyList<EngineRegistration> EngineRegistrations =>
        _gtpEngineProfiles.Select(profile => profile.ToRegistration()).ToArray();

    public void ApplyEngineRegistration(EngineRegistration registration)
    {
        var profile = _gtpEngineProfiles.FirstOrDefault(item => item.Id == registration.Id);
        if (profile is not null) registration.CopyRegistrationTo(profile);
    }
}
