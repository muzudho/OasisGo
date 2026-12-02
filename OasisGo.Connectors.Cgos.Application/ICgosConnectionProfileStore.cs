namespace OasisGo.Connectors.Cgos.Application;



/// <summary>Persistence boundary for the CGOS connection collection.</summary>
public interface ICgosConnectionProfileStore
{
    string ListPath { get; }
    IReadOnlyList<CgosConnectionProfile> Load();
    void Save(IEnumerable<CgosConnectionProfile> profiles);
}
