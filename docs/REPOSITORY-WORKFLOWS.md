# Repository workflows

Select **File > Add existing repository** to choose an existing Git worktree. The app verifies its Git root before opening it.

Select **File > New local repository** to enter a name and an existing parent folder. The app creates a new folder under that parent. Description is saved as Git repository metadata and is included in README.md when **Initialize with a README** is checked. Git ignore choices are None, CANoe / vTESTstudio, C# / .NET, or Python. License choices are None and MIT; MIT uses the configured Git `user.name` as the copyright holder. Generated files are initially uncommitted so you can review and commit them yourself. An existing destination is never overwritten.

Select **File > Clone repository** to enter a remote URL or choose a signed-in Gitea repository. Select an existing local parent folder; the app shows the new destination folder name derived from the remote before cloning.

The repository picker shows Pull and Push counts for each repository with a tracking branch. The current branch's buttons show the same counts. These are **local counts from the last fetch**. Use **Fetch origin** in each repository to discover newer remote commits; background checks of saved repositories do not contact the network. A local repository without an upstream shows **Local**.
