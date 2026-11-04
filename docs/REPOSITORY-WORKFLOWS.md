# Repository workflows

Select **File > Add existing repository** to choose an existing Git worktree. The app verifies its Git root before opening it.

Select **File > New local repository** to enter a name and an existing parent folder. The app creates a new folder under that parent. Description is saved as Git repository metadata and is included in README.md when **Initialize with a README** is checked. Git ignore choices are None, CANoe / vTESTstudio, C# / .NET, or Python. License choices are None and MIT; MIT uses the configured Git `user.name` as the copyright holder. Generated files are initially uncommitted so you can review and commit them yourself. An existing destination is never overwritten.

Select **File > Clone repository** to enter a remote URL or choose a signed-in Gitea repository. Select an existing local parent folder; the app shows the new destination folder name derived from the remote before cloning.

After committing a new local repository, select **Publish to Gitea** in the result banner (or the top toolbar). Sign in if prompted, confirm the private repository name, then select **Push now** to upload your branch. Publishing creates a private repository on Gitea and adds its URL as `origin`; it does not push until you choose Push. If the repository already exists on the server, use **Git actions > Set origin URL** with its clone URL, then Push. The History view loads commit metadata and the changed-file list first; select a file to inspect its patch. An oversized file patch shows a size message while the remaining history stays usable.

The repository picker shows Pull and Push counts for each repository with a tracking branch. The current branch's buttons show the same counts. These are **local counts from the last fetch**. Use **Fetch origin** in each repository to discover newer remote commits; background checks of saved repositories do not contact the network. A local repository without an upstream shows **Local**.
