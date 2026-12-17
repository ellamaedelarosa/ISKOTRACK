# Notifications + Reports (for ellamaedelarosa/ISKOTRACK, master)

1. Unzip this over the repo folder (the one that has `ISKOTRACK.slnx`). Choose Replace.
2. Package Manager Console:
   ```
   Add-Migration AddNotifications
   Update-Database
   ```
3. Stop the app fully, rebuild, run, then Ctrl+F5.

New: Notification model + table, NotificationService, NotificationsController, NotificationBell view component,
ReportsController, report views, CSS (appended at the end of site.css).
Changed (small edits): ApplicationsController (UpdateStatus), ApplicationDocumentsController (Review),
AnnouncementsController (Create), ApplicationDbContext, Program.cs, _AppLayout, _Icon, site.css.
