# Release notes

`release.yml` publishes `{Version}.md` from this folder as the notes of the GitHub release `v{Version}`, where
`{Version}` is `Version` in `Directory.Build.props` (TASK-128). A publishing run fails without it; a dry run
only warns.

Write the file on the branch that sets the version, before the release is dispatched: what changed for a user,
then anything they must do. The file can be that version's section of [CHANGELOG.md](../../../CHANGELOG.md).

Every release's notes carry the supported-versions paragraph, word for word, from
[the minimum point release decision](../../decisions/2026-12-09-minimum-point-release-per-year.md) (*Release-notes
text*), starting `**Supported Revit versions:**`. A publishing run fails without it (TASK-147 AC#3).

They also link the changelog and the security policy, by full URL (a release body does not resolve relative links).
A publishing run fails without both (TASK-196):

```markdown
What changed: [CHANGELOG.md](https://github.com/primeBeri/radkit-revit/blob/master/CHANGELOG.md). To report a
security problem: [SECURITY.md](https://github.com/primeBeri/radkit-revit/blob/master/SECURITY.md).
```
