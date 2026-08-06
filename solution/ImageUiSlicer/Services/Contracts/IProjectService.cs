using ImageUiSlicer.Models;

namespace ImageUiSlicer.Services.Contracts;

public interface IProjectService
{
    ProjectModel Load(string path);

    ProjectLoadResult LoadWithReport(string path);

    void Save(ProjectModel project, string path);
}
