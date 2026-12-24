# Changelog

All notable changes to the Kanban Task Board app, by version. Newest first.

> Note on numbering: versions briefly reached 1.2.0 on 2026-08-14 before a deliberate decision to
> stay in 0.x while the app is still under active development; the next release after 1.2.0 was
> renumbered 0.7.0 and versioning has continued from there.

## 0.189.0 — 2026-12-24

> - New: Redo. Ctrl+Y, or the Redo button under Undo, does again what Undo took back. It is there until the next change to a task.
> - New: The colour that highlights an overdue task's name and due date can be chosen in Settings, on the Board tab. The text on it turns white when the colour is dark.
> - Improved: A task started from an Outlook email, or from a file or email dropped on the board, opens with the cursor in Project, since the task already has its name. Ctrl+click on Add to Kanban still starts the task in Waiting, with Waiting On showing.
> - Improved: The box that has the cursor has a blue border, in every window: text boxes, date boxes, drop-down lists, check boxes and buttons. A box the mouse is only passing over turns grey, so blue always shows where typing will go. Every box has the same border, Notes included, and there is no dashed line round a button or check box.
> - Improved: In the task window, Tab now stops at Today and Clear beside the Start date, and at AM, PM and Clear beside the time, as it already did beside the Due date.
> - New: Settings, General tab, Typing: Colour the inside of the box the cursor is in. It adds a light blue inside to the blue border. Notes and the other large boxes stay white.
> - Improved: Mark emails as read now waits until the task is saved. An email stays unread when the task is cancelled, or when it could not be started because another window was open. Close and reopen Outlook once after updating, so its button picks up the change.
> - Fixed: The Colour menus show each colour beside its name, on a task's right-click menu and for a column's colour in Settings.
> - Improved: Compact Cards and Swim lanes are outlined while they are on, like Hide Future, Hide Buttons, the sort buttons and the due buttons.
> - Fixed: With the columns shown as blocks and Done hidden, changing a filter could freeze the board for several seconds. It now updates in a fraction of a second.

## 0.188.0 — 2026-12-20

> - Changed: Button colours are kept in the task file, like every other setting, so each task file can have its own. A task file without a choice yet starts with the colours used until now.

## 0.187.0 — 2026-12-19

> - New: In the Imported Tasks list, Who takes several people. Click it to tick as many as the task needs; the first ticked is the lead.
> - Improved: In the import template, the Who column is wider and explains how to give a task several people: pick one from the list, or type the names with a semicolon between them.
> - Improved: An imported Who cell can also list its people one per line.
> - New: In Archived Tasks and Deleted Tasks, select several tasks with Shift or Ctrl and click, or all of them with Select All (Ctrl+A). Reactivate to To Do and the new Permanently Delete button work on everything selected, after one question.
> - Fixed: Settings is dark in dark mode. Before, its pages stayed white, which made their headings and labels hard to read.
> - Improved: Tabs in Settings, Help, the Report Builder, Task Files and the task window follow the light or dark theme, with a coloured line on the chosen tab.

## 0.186.0 — 2026-12-19

> - New: Export tasks to a .kanbanexport file to take them to another task file or another PC, with every detail, formatted notes, colours, attached files and the links between them.
> - New: Right-click Import Tasks to export the filtered view or the selected tasks; right-click a task, a selection, or a column or block heading to export those tasks.
> - New: Import Tasks reads a task export, whether it is double-clicked, dropped on the window or chosen with Choose File to Import. Importing it again updates the same tasks rather than adding copies.
> - New: Next Actions, a box above Notes in the task window, for what to do next on a task. Search, emails, Excel files, exports, reports, templates and repeating tasks all carry it.
> - New: Large cards show a task's next actions. A checkbox in Settings, Board tab, under Large cards show, turns them off and on.
> - New: The Imported Tasks list has a box at the top of its Imported column that checks or unchecks every task at once.
> - Changed: In the New Task and Edit Task windows, the task is one line, up to 255 characters, and Enter saves the task. Text pasted with line breaks comes in on one line. A task written on several lines before keeps them unless its words are changed.
> - Improved: In the Edit Task window, the green Mark Done tick sits above Cancel.
> - New: A task with a colour shows it behind the whole New Task or Edit Task window, which changes as you pick another colour.
> - Improved: Sub-tasks sit in two columns on the Secondary tab, taking half the room. Drag one by its handle to move it, across or down.
> - Improved: The Secondary tab now runs flags, link, related tasks, sub-tasks, custom fields, then attachments.
> - Improved: The import template keeps a task's title to one line of up to 255 characters, and a line break in an imported title becomes a space.
> - Improved: Saving a custom filter to a slot already in use asks before replacing the filter it holds.
> - Improved: When an update adds something new to the task file, a copy of the file is saved to the Backups folder first, even with automatic backups turned off.
> - Improved: If the app stops responding, its error log now records when, for how long and what it was waiting on, so a problem report can show the cause. Nothing is sent unless you send it, and the Privacy Note describes what is recorded.
> - Fixed: A window moved to a larger screen can now be stretched or maximized to fill it. Before, it stayed limited to the size of the screen it had opened on.
> - Fixed: A window left large on a second screen opens at that size again, rather than cut down to the size of the main screen.
> - Maintenance: internal improvements to keep the app reliable and easy to update; no change to how the app looks or works.

## 0.185.0 — 2026-12-12

> - New: Help has a Search box above its topics. Type a word or two to see only the topics that mention them, with the matching lines highlighted.
> - New: Hold Ctrl and click Add to Kanban in classic Outlook to start the task in Waiting, with the cursor in Waiting On.
> - New: Settings, General tab, can mark emails as read when the Add to Kanban button in classic Outlook starts a task from them. It is off at first.
> - New: Right-click a column's name to hide it from the board. Its tasks are kept, still count and can still be moved to it, and the columns left share its room.
> - New: Right-click any column's name to show a hidden column again. Each task file remembers which columns are hidden.
> - New: When columns you added make more rows of blocks, a cross sits on each line between the rows. Drag one to make the rows above and below it taller or shorter.
> - Improved: The New Task and Edit Task windows show the task's words in the blue band at the top, smaller and quieter than the window's name. They follow the Task box as you type.
> - Improved: In the New Task and Edit Task windows, Waiting On now sits on the Main tab under Category. It shows when the category is Waiting, or when the task is already waiting on something.
> - Improved: The New Task and Edit Task windows are more compact, with less space between their fields.
> - Fixed: The next copy of a recurring task now starts in the column the task left when it was finished, so a category you changed carries on. Before, every copy went back to To Do.
> - Improved: A task that other open tasks are waiting on now says Blocking in red on its card, as a blocked task already did. In the task window and the card's Related Tasks menu, Blocks shows in red while the task it blocks is still open.
> - Changed: The Within a Week filter button is now This Week. It shows tasks due by the end of this week, overdue tasks, and tasks starting this week. Weeks start on Monday, or on Sunday if you choose it in Settings. A saved filter that used Within a Week now uses This Week.
> - New: A task that depends on a task still open can't be marked Done, whichever way you finish it. A message names the task it is waiting on.
> - Changed: The This Week count at the top of the board now counts the same tasks as the This Week button, leaving out Done: due by the end of this week, overdue, or starting this week.
> - Improved: Setup's Outlook box now has a page of its own, lines up properly at every display scaling, and is ticked each time Setup runs.
> - Improved: Help explains that running Setup with the Outlook box unticked removes the Add to Kanban button. To keep it off, untick the box with each update; switching it off in Outlook lasts only until the next update.
> - Improved: Help says that in the new Outlook, you drag the email onto the board to start a task from it.
> - Fixed: The plus, minus, cross and tick marks on small buttons now sit exactly in the middle of their buttons. Before, they sat a little low, most of all the tick on the green Done button. This covers the New Task and Edit Task windows, the Done button on task cards, and clearing a project's or goal's dates.
> - Improved: The New Task and Edit Task windows open much faster, most of all for a task with sub-tasks.
> - Improved: Spelling is now checked a moment after the window appears, and in a sub-task once you click into it.
> - Changed: An email or file dropped on the Task or Notes box in the task window is now attached, as anywhere else in the window. Before, an email's sender, subject and other details were pasted into the box as text.
> - New: The task window now opens where you last left it, for every task.
> - Fixed: Dragging a folder onto a task, or into the task window, now attaches a copy of the folder with everything in it. Before, it failed with an access denied message.
> - New: An attached folder goes into an email or a calendar appointment as a .zip file.
> - Improved: In the Waiting On List, the number of tasks waiting on each answer now has a column of its own.
> - New: In the Waiting On List, Ctrl+click or Shift+click to pick several answers and delete them together. Clearing them from their tasks is one step that Undo brings back.
> - Fixed: The buttons at the bottom of the Waiting On List are now evenly spaced.
> - Improved: The buttons at the bottom of every window now sit the same distance below the window's contents.
> - Improved: Drop-down lists and date boxes now have the same inner spacing in every window, and the buttons in Settings are all one size.
> - Improved: Every button now uses capitals for its main words, such as Copy Details and Reset All Fields.
> - New: Each column you add gets a move button on the cards, with a letter from its name. Settings, Card buttons, can switch each one off, as for the standard columns.
> - Improved: Settings lists the card buttons in two columns read top to bottom, with the move buttons first.
> - New: Skip, on the right-click menu of a repeating task, drops this occurrence and puts the next one on the board in the same column. Undo brings it back.
> - New: Click a task to select it, then press Delete to delete it, with the same question as its Delete button.
> - New: Drag the inner edge of the button column to make it wider, so long project, person and goal names fit. Double-click the edge to put it back.
> - New: Each column can have a colour of its own: one of the card colours, or any other colour. The button beside the column's name in Settings, Columns, shows it and changes it.
> - Improved: In the Report Builder, picking a saved view fills in its choices straight away, with no Load button. If you changed anything first, you are asked before your choices are replaced.
> - New: The task window has a Today button beside the start date, as it has beside the due date. The start and due date boxes are the same width.
> - Maintenance: internal improvements to keep the app reliable and easy to update; no change to how the app looks or works.

## 0.184.0 — 2026-12-06

> - New: An Add to Kanban button in classic Outlook starts a new task from the selected email, with the email attached and the task named after its subject.
> - New: The button is on the Home tab of the mail view, on the right-click menu of one or several emails, and on an email opened in its own window. Several emails make one task, with all of them attached.
> - New: Setup offers the button in a check box that is ticked by default. It works with classic Outlook only, not the new Outlook.
> - Improved: The Privacy Note now says that the button saves a copy of the selected email on your computer to attach it to the task, and that nothing is sent anywhere.

## 0.183.0 — 2026-12-05

> - New: Choose the button colours in Settings. Colourful keeps each button its own colour; Blue, Slate, Green, Beige, Grey and Plum use shades of one colour for every button.
> - New: The buttons change as you choose, so you can see each choice before saving it. Close and Delete stay red in every choice, and only the buttons change.
> - New: Drop a file, or an email or attachment from Outlook, anywhere on the board outside a task card to add a new task with it attached. The program asks first, the new task starts with the email's subject or the file's name, and the New Task window can still be cancelled.
> - Improved: Dragging a file over any part of the board that shows brings the board to the front, ready for the drop.
> - Improved: The Privacy Note now mentions that your button colour choice is kept in the small settings file on your computer.

- Button colours are kept per PC in config.json and applied at start-up (Theming/ButtonColours). The single-colour choices are drawn solid rather than at three-quarter strength, so white text keeps a 4.5:1 contrast over either theme's panel.

## 0.182.2 — 2026-12-05

> - Maintenance: internal improvements to keep the app reliable and easy to update; no change to how the app looks or works.

## 0.182.1 — 2026-12-03

> - Improved: The place to drop attachments in the task window is now a large box that lights up while a file is dragged over it.
> - Improved: A file or Outlook email dropped almost anywhere on the task window is attached, and the Secondary tab opens to show it.

## 0.182.0 — 2026-12-03

> - New: A task or tasks emailed from the app now arrive with a task file attached beside the Excel file. Double-clicking it opens Kanban Task Board, or brings it forward if it is already open, and offers to import the tasks.
> - Improved: The import from a task file works as before: you confirm what will be added or updated, answer any question about a task changed in two places, and review the tasks afterwards.
> - Improved: A task file can also be dropped on the Import Tasks window, and the Excel file remains attached for anyone who does not have the program set up to open task files.

- Task files use the .kanbantask extension (.kanbantask-test for the Test build), registered for the signed-in user by the app at start-up and by Setup, and removed on uninstall.

## 0.181.0 — 2026-12-01

> - New: Right-click a project, priority, person or goal in the board's filter lists to hide their tasks, and right-click again to show them.
> - Improved: The Goal filter is now a list like Project, so several goals can be picked at once, a goal can be hidden with a right-click, and the list can be resized by dragging the bar under it.
> - Fixed: Right-clicking a hidden project, priority, person or goal now reliably shows its tasks again.
> - Fixed: A task link in an email from someone who sent a shared task back now opens your copy of the task, instead of saying it belongs to another task file.
> - New: Hidden names are struck through in red, and the line under the title says what is hidden.
> - New: Custom filter slots and the remembered last view keep hidden names.

## 0.180.1 — 2026-11-28

> - Maintenance: internal improvements to keep the app reliable and easy to update; no change to how the app looks or works.

## 0.180.0 — 2026-11-27

> - Improved: the button column uses one colour for each kind of job: sorting, view switches, due-date filters, your lists, ways to look at your work, and tasks moving in or out. New Task is the one green button.
> - Improved: the filter labels are coloured by group (the dates; project, priority and who; goal, flag, waiting and keyword), with a little space between the groups, and Clear Filters is a solid button.
> - Improved: Dark Mode now sits with Settings, Help and Close, and Reminders sits with Archive Done, View Archived and Import Tasks.
> - Improved: the Waiting On button shows how many tasks are waiting in a small badge.
> - New: deleting a project or a person that tasks use asks where those tasks should go. Pick another project or person to move them all in one step, or leave them with no project or unassigned as before. Archived and deleted tasks move too.
> - New: right-click a due-date filter button that is on, such as No Due Date or Waiting On, to turn it off. The other filters stay as they are.
> - Improved: every button in the left column is a little softer, so the column sits more quietly beside the board.
> - Improved: the move, done and delete buttons on task cards are softer versions of their colours, and the project name on each card is navy.
> - Improved: the board's header matches the title band on every dialog, with a gold line beneath it. In the dark theme each column has a line of its own colour along its top.

## 0.179.0 — 2026-11-26

> - New: Import Tasks has a Review each import choice. Untick it to import everything in a file at once, with no list to confirm and no review afterwards, which makes setting up many projects quicker. The window stays open for the next file, and the choice is remembered.
> - New: the list of imported tasks has a Delete button on each row, so a task you do not want can be left out of the import. Deleted tasks go to Deleted Tasks when you save, where they can be restored.
> - Improved: every dialog has a title band across the top, with the title in capitals and a gold line beneath it. Headings that only repeated the title are gone, and Help, About and the Dashboard show their extra detail at the right of the band.
> - Improved: messages show their heading in the title band, beside a symbol for the kind of message, in the same text size as the rest of the program. A message with nothing to decide has a Close button.
> - Improved: footer buttons are one size throughout, and every dialog has the same margin around its contents. Buttons that save and close now say Save and Close, and Mass Update's button says Update Tasks.
> - Improved: most buttons now have an underlined letter in every window: hold Alt and press it to use the button. Help, Close, Cancel, Save, New and Delete keep their usual keys instead.
> - Improved: windows no longer show a white box for a moment as they open.
> - Improved: the lines between groups of buttons match the borders of the boxes around them.
> - Fixed: Mass Update could fail to open when its lists mixed plain choices with projects, goals or people.

## 0.178.2 — 2026-11-25

> - Fixed: if the board cannot be drawn as blocks, it is now shown as ordinary columns for the rest of the session instead of freezing. Blocks stays switched on in Settings and is tried again the next time the app starts.
> - Improved: the error log records the app's version and writes a repeated error once with a count, which makes problem reports easier to follow.

## 0.178.1 — 2026-11-25

> - Improved: filtering the board is quicker, most of all with the task columns shown as blocks. Only the tasks in view are drawn, each task card is faster to draw, and the board that is not on screen no longer does any work.

## 0.178.0 — 2026-11-24

> - New: hold Shift while dragging the cross between the blocks to move it only across, or only up and down.

## 0.177.0 — 2026-11-24

> - New: with the task columns shown as blocks, drag the cross where the blocks meet to make them wider, narrower, taller or shorter. Double-click the cross to make them even again. The sizes are remembered.
> - New: the Quick Add box has a goal choice beside the project, and starts on the goal you used last.

## 0.176.0 — 2026-11-23

> - New: the task columns can be shown as blocks, with To Do and In Progress across the top, On Hold and Waiting below, and Done down the right. Each block shows its tasks in as many columns as fit the screen. Turn it on in Settings, on the Board tab; it is off until you do.
> - New: a ready-made Today and This Week report lists what is overdue, due today and due later this week, with just each task, its priority and when it is due. Quick Report opens on it at first.
> - New: the Report Builder can make short reports with just the task, its priority and its due date, group tasks by when they are due, and pick the tasks due this week.
> - In a short report, each task's priority and due date sit at the right of its line, lined up down the page, whenever they fit.
> - Fixed: in reports saved as PDF, each task's shading now sits behind its text, and group headings no longer run into the task above.
> - Improved: the Report Builder window can be resized, and it opens at the size it was left.

## 0.175.0 — 2026-11-23

> - New: Settings has a Card buttons choice on the Board tab, so you can pick which buttons appear on a task card: the move buttons, Done, Delete, and the flag, email and calendar buttons.
> - Hide Buttons still takes every button off the cards at once, and Show Buttons brings back the ones you have ticked.
> - Improved: the buttons left on a card are arranged to fit. When there is room, the flag, email and calendar buttons join the row at the bottom of the card, and in a narrow column the buttons split into even rows.

## 0.174.2 — 2026-11-22

> - The version, About link, copyright and "Designed in Canada" at the foot of the button column are easier to read, in a darker grey with the standard Windows link blue.
> - The copyright line at the bottom of each window, and the heading of the About window, are sized and spaced more evenly.

## 0.174.1 — 2026-11-21

> - Maintenance: internal improvements to keep the app reliable and easy to update; no change to how the app looks or works.

## 0.174.0 — 2026-11-21

> - New: sub-tasks can be choices. Tick Pick one beside Sub-tasks on the task screen, and each sub-task gets a round button so only one of them can be picked.
> - Pick a choice on the task screen or straight on the card. Click another to change it, and use Clear (or click the picked one on the card) to pick none.
> - The card shows the choice, such as Chosen: Option B, in place of a count. Reports, Copy as Text and emailed tasks show the choices the same way.
> - A repeating task's next occurrence, a duplicate and a template keep the choices, with none picked yet. The sub-task summary in reports counts how often each was chosen.
> - In Excel files, choices are written one per line starting ( ), with the picked one starting (x), and are read back the same way.

## 0.173.2 — 2026-11-21

> - New: the Quick Entries list's right-click menu can now set a task's goal, or clear it.

## 0.173.1 — 2026-11-20

> - New: the Quick Add box can be moved. Drag it by its edge or heading, and it opens in the same place next time.

## 0.173.0 — 2026-11-20

> - Fixed: words in your spelling dictionary are now checked on each PC. When Windows is not applying the list on a PC, your words are kept in Windows' own dictionary so they are accepted there too.
> - New: Settings, General tab, has a Check Spelling button that tests the dictionary on this PC and reports what it found.
> - New: right-click a task in the Quick Entries list to review it, mark it reviewed, delete it, or change its priority, due date, project or who. The Delete key deletes, after asking.

## 0.172.0 — 2026-11-19

> - New: tasks entered with Quick Add (Ctrl+Alt+N) are marked for review. Their cards show a Review tag, and the button column shows Review (N) while any are waiting.
> - New: Review (N), or Alt+Q, lists the quick entries. Review opens them one after another in the full task window, with a strip to move between them.
> - New: Reviewed saves the task and takes it off the list. Mark Reviewed, in the list or on the card's right-click menu, does so without opening it.

## 0.171.0 — 2026-11-18

> - New: custom fields. Define up to ten fields of your own for tasks: in Settings, on the Board tab, choose Manage Custom Fields, name each field and choose text, number, date or yes/no. Tick Active to make a field available to pick.
> - Each task has only the custom fields you choose for it. A new task starts with none. On the Secondary tab, click + beside Custom fields to add one, and click - to take it off.
> - A project can list the fields its new tasks start with, a template carries the fields it was saved with, and Mass Update can add a field to many tasks at once or take it off.
> - For a repeating task, each field has a Keep on repeat tick: the next occurrence keeps the field and its value, or starts with the field empty.
> - The task screen now has two tabs. Main holds the essentials and Secondary holds the rest, including your custom fields. The Simple View is unchanged.
> - Switching a field off only stops it being offered: the values tasks hold are kept and come back when it is switched on again.
> - Custom fields work with the rest of the program. The Keyword filter searches them, the Report Builder can show them under each task and search one of them, and they go into Excel files, emailed tasks, Copy as Text, repeating tasks and duplicates.
> - Between task files, a field goes by its name: Excel files, emailed tasks and Copy to Another Task File put a value in the field of the same name.

## 0.170.0 — 2026-11-17

> - New: in the Report Builder, search task titles. Only tasks whose title contains what you type are in the report, for task lists and statistics. A saved view keeps the search.
> - The Report Builder is now in three tabs, Filters, Content and Layout, and is wider, so the form no longer runs long.

## 0.169.0 — 2026-11-17

> - New: in the Report Builder, a task list can show the sub-task completion summary on its own. Tick Summary only to leave out the list of tasks.
> - New: statistics reports have a Sub-tasks section, showing how many times each sub-task was ticked on the tasks finished in the period. For a repeating task, this shows how often each step gets done.

## 0.168.0 — 2026-11-16

> - New: each task file remembers its own layout. Switching to a file puts the board and its other windows (Gantt, Calendar, Dashboard, Report Builder, Settings) where they were, full screen included.
> - New: the layout is kept separately on each computer, so a laptop and a desktop with different screens each keep their own.
> - Improved: the board now reopens full screen when it was closed full screen, even without the Start in full screen setting.

## 0.167.1 — 2026-11-14

> - Maintenance: saving a change to a task is quicker, and its history line is now written together with the change; no change to how the app looks or works.

## 0.167.0 — 2026-11-11

> - New: the Add Task and Edit Task window has a Simple View button beside Add Task. It shows only project, goal, task, due date, recurring and who; Full View brings every field back.
> - New: Settings, General tab, has a Task window setting that chooses whether the window opens in the full or the simplified view.
> - Nothing hidden by the simple view is lost or changed when a task is saved.

## 0.166.1 — 2026-11-10

> - New: drag the bar between the Priority and Who filter lists to change how wide each one is; double-click the bar to reset them. Your choice is remembered.

## 0.166.0 — 2026-11-10

> - New: every task now keeps a history of its changes, including what changed, when, and on which computer.
> - New: open a task and hover over the History line to see everything that has happened to it, newest first.
> - Improved: when a task's notes change, the history keeps the start of the earlier wording.

- Developer detail: each save writes one `Edited` row of field changes in `CardHistory` (new `Computer` column, file format 18, not stamped); flags, people and sub-tasks log from their own writes.

## 0.165.9 — 2026-11-09

> - Faster: on a large board with related tasks, each change to a task (editing, moving, adding, linking) now takes a fraction of the time it did.

## 0.165.8 — 2026-11-09

> - Fixed: in Manage Task Files, Edit Name now keeps the new name and description the first time you use it. Before, the change could be lost until another change had been made in the window.

## 0.165.7 — 2026-11-08

> - New: add columns of your own, ten in all counting the five that come with the board. In Settings, on the Board tab, type a name and choose Add Column.
> - An added column sits before Done. Move it with the arrows or remove it with the cross; its tasks go to the first column.
> - Tasks can be dragged to an added column or put there with Move To, the task screen, Mass Update, swim lanes and reports. Added columns have no move button on the cards.
> - The colours of the standard columns now stay the same however many columns are added.
> - In the button column, the task file box and the filters from From down to Clear Filters are now the same width as the top row of buttons.

## 0.165.6 — 2026-11-08

> - Fixed: right-clicking the Swim lanes button straight after choosing a grouping now clears the lanes with one click. Before, the choice could land after the click and put the lanes back.
> - Fixed: a task dragged to another swim lane, or moved by the sort after a change of project, goal or person, no longer shows twice in its new lane.

## 0.165.5 — 2026-11-08

> - Improved: in the Gantt view, each project or goal now has its name and counts on a line of its own, with a line under it across the full width, as in swimlanes. The printout has it too.
> - Fixed: a single right-click on the Swim lanes button now clears the lanes.

## 0.165.4 — 2026-11-08

> - Fixed: Help's Close button, and Esc, close the Help window again.
> - Improved: in swimlanes, each lane's line now runs under its title, the full width of the board.
> - Improved: Help is up to date. Quick keys now list the Calendar, selecting every task showing, and the keys for the task screen and the Gantt and Calendar views, and a few out-of-date points are corrected.

## 0.165.3 — 2026-11-07

> - Improved: the Gantt view now starts its weeks on the day chosen in Settings, Monday or Sunday, as the Calendar does.
> - Fixed: the Calendar's Month view no longer runs back through earlier months by itself after switching from Week or Day view, which also kept the Calendar from closing.
> - New: when Setup finishes, it can start Kanban Task Board for you. The Start box on the last page is ticked; untick it to finish without starting.

## 0.165.2 — 2026-11-07

> - Improved: Help no longer blocks the rest of the program. It opens beside whatever you are doing, such as a task, Settings or a report, and you can keep using both. There is one Help window, so asking for another topic takes it there.
> - Improved: swimlanes with no tasks are now left out, and every lane shows while a task is being dragged so it can be dropped on an empty one. A lane is now just its name with a small arrow and a line across the board, in place of the rounded label.
> - Improved: in Assigned To lanes a task now shows in the lane of every person on it, so adding a person puts the task in their lane (showing the lane if a filter had hidden it). Dragging from one person's lane to another's swaps the person.

## 0.165.1 — 2026-11-07

> - Improved: the Calendar's Month view now scrolls on without stopping, a week at a time, with every other month shaded and the title naming the month at the top.
> - New: choose whether weeks start on Monday or Sunday, in Settings, General tab.
> - Improved: with swimlanes on, a filter now leaves out every project, goal or person lane that has none of the filtered tasks.
> - New: the Calendar's No Due Date list can be sorted A to Z or Z to A, or grouped by project or by goal.
> - Improved: the Gantt and Calendar buttons now sit together on one row, and the Swim lanes button is beside Compact Cards and Hide Buttons. Right-click the Swim lanes button to clear the lanes.

## 0.165.0 — 2026-11-07

> - New: Task Files. The Task file button at the top of the button column names the file that is open and switches to another without restarting the app. Manage Task Files lists every task file on this PC with a name, a description and when it was last opened. From there you can make a new file, duplicate one as a separate board, add a file copied from another computer (used where it is, or copied first to a folder you choose), move or reconnect a file, choose the file that opens at startup, take a file off the list, or send one to the Recycle Bin.
> - New: task-file templates. Save a file's columns, priorities, projects, goals, people, flags, settings and, if you like, its open tasks as a template, then start new task files from it. Templates can be renamed, updated from the open file, duplicated and deleted, and kept in a folder of your choosing.
> - New: related tasks. On the task screen, Related tasks links a task to others: related to, depends on, blocks, child of or parent of. Each link shows the other task's title, which opens it over the one you are editing, and where it is now. Links that would make a circle, give a task two parents or repeat a link are refused. A card with links shows how many, and shows in red that it is blocked while a task it depends on is still open. Right-click a card, Related Tasks, opens a linked task.
> - New: Mass Update. Right-click picked tasks, Mass Update, and tick the fields to change on all of them: project, goal, people, priority, category, due date (set, clear, or shift by a number of days), colour, a flag, or what they are waiting on. Anything unticked is left alone, you see what will change before it does, and Undo takes it all back in one step. Ctrl+A picks every task showing.
> - New: Copy to Another Task File, in the right-click menu of picked tasks.
> - New: swimlanes. The Swim lanes button draws the board as horizontal lanes grouped by project, goal or who a task is assigned to, each with the usual columns across it and a last lane for tasks with none. Lanes collapse and expand, with Expand All and Collapse All, and show how many tasks they hold. Dragging a task to another lane changes its project, goal or lead; filters, sorting and the cards themselves work as before.
> - New: a Calendar view. The Calendar button (Alt+C) shows tasks on the days they are due, by month, week or day, with arrows, Today and Select a date. Tasks show their priority or card colour, finished ones struck through and overdue ones outlined in red. Double-click a day to add a task due that day, drag a task to another day to change its due date, and open or right-click a task as on the board. A No Due Date list beside the calendar holds the undated tasks, which can be dragged onto a day. It uses the same filters as the Gantt view, and can hide weekends.
> - Changed: the Timeline is now called Gantt, in its button, window, help and printouts. It works as before.
- Settings, Data and files tab: the recent-files list is replaced by the Manage Task Files button.
- If an unexpected error happens several times in a row, you are now asked about it once instead of once for each time.
- A task file now carries an identity of its own, so a file copied to another computer is recognised as the same file, while a duplicate becomes a separate board.
- The window title names the open task file.

## 0.164.1 — 2026-11-07

> - Improved: the Licence Agreement now states plainly that liability is CAD $0 for Jeremy Hillier Consulting Inc and for Jeremy Hillier personally, whether or not you have paid. Its main points and section references were brought into line.

## 0.164.0 — 2026-10-28

> - New: right-click a task's box on the Timeline for the same menu as a card on the board: Mark as Done, Edit Task, Copy, Duplicate, Move To, Set Due Date, Priority, Assign To, Project, Goal, Waiting On, Colour, Add Flag, email and calendar actions, and Delete. The Timeline redraws for whatever changed.
> - New: pick a task's card colour on the task screen. A row of colour swatches sits beside Force edit upon completion, None first; the chosen colour has a ring around it. A new task can be given its colour before it is saved.
> - New: a card's colour shows on the Timeline. Its box is filled with the colour, in the theme's shade, with a stripe of its priority colour down the left; a box started before the dates shown has the colour inside its dashed outline. The printed Timeline fills the box the same way.

## 0.163.0 — 2026-10-28

> - New: give a task card a background colour. Right-click the card, choose Colour, and pick one of eight; None takes it off. With several cards selected, Colour All. The colour has its own shade in the dark theme, and Undo puts the old colour back.
> - New: report on emailed tasks for follow-up. The Report Builder has two new options: Include when each task was emailed and to whom, which adds an Emailed line under each task with the latest time, recipients and how many times in all, and Emailed tasks only, which leaves out every task never emailed. Both are kept in a saved view, so Quick Report runs them too.
> - Improved: the Task and Notes boxes in the task window can be dragged taller or shorter, by the grip under each. Each task remembers its own heights, and a new task starts at the heights you last used for a new task.
> - Improved: in the task window, Save as Template, Email, Schedule and Send Back are on a row of their own, so the lines saying when the task was last changed, emailed and scheduled have the whole width and are no longer cut short.
> - Improved: the Update Version button stays after a restart. It is shown until the app has been updated past that version, or the version is skipped.
- A task file that holds a coloured card is marked, so an older copy of the app warns before opening it.


## 0.162.0 — 2026-10-27

> - New: dates can be changed by dragging on the Timeline. Drag a task's box to move the whole task, drag the end of its line to change the due date, and drag a milestone or a target diamond to change its date.
> - New: an Undo button on the Timeline (or Ctrl+Z) takes back the dates changed by dragging, one at a time.

## 0.161.1 — 2026-10-27

> - Fixed: words added to your spelling dictionary are now remembered across every task file used on this computer, so a word added in one file is no longer flagged when another file is opened.

## 0.161.0 — 2026-10-27

> - Improved: the right-hand edge of a table in Notes can be dragged too, so the table can be made narrower than the box and the last column resized. Drag it back to fill the box again.


## 0.160.0 — 2026-10-27

> - New: mark a goal complete. In Manage Goals, tick Complete on a finished goal, or right-click the goal on the Timeline and choose Mark Goal Complete. Untick it, or choose Reopen Goal, to open it again.
- A complete goal stays on the tasks that have it, but it is no longer offered when you add or edit a task or in the Goal filter. Switching a goal off with Active still works as before.
- On the Timeline a complete goal is hidden until you tick Include Done tasks. It then shows in green with the date it was completed, and its target no longer counts as missed.
- If a goal still has open tasks when you mark it complete, you are told how many and asked to confirm. The tasks are not changed.
- A task file that holds a completed goal is marked, so an older copy of the app warns before opening it.


## 0.159.0 — 2026-10-26

> - New: drag the line between two columns of a table in Notes to change their widths. The pointer changes to a resize arrow over the line, and the widths are kept with the notes.


## 0.158.1 — 2026-10-26

> - Improved: on the Timeline, the line to a task's due date now leaves the middle of the task's right side, so it is clear which task it belongs to. It ends exactly on the due day, on screen and in print.
> - Fixed: a table pasted into Notes from Excel or Word now shows lines around its cells straight away.


## 0.158.0 — 2026-10-26

> - New: Notes in the task window can be formatted: bold, italic, underline, left, centre or right alignment, and tables. A bar above the Notes box has the buttons; Table inserts a grid, and adds or removes its rows and columns.
> - Improved: tables pasted from Word or Excel into Notes keep their grid. Everywhere else - cards, emails, reports and Excel - the notes appear as plain text, with a table as tab-separated rows, so nothing else changes.


## 0.157.1 — 2026-10-26

> - Improved: Help has a list of topics down the left. Click one to jump straight to it; the list follows as you scroll. The Help window is also a little wider.
> - Improved: Help has a new Where your files are section. It says where the task file, attachments, backups, error log and your settings are kept, which folders are temporary, and where the program itself is installed.


## 0.157.0 — 2026-10-25

> - New: a repeating task can come back every 2nd, 3rd or Nth time, not just every time. Pick Annually and set every to 2 for every 2 years; Weekly with 3 is every 3 weeks, Monthly with 6 is every 6 months. It works for Daily, Weekly, Monthly, Quarterly and Annually.
- The card, Copy as Text and task emails say it in words, for example Repeats every 2 years, and Excel imports and exports carry it as Every 2 years.
- A task file that holds one is marked, so an older copy of the app warns before opening it instead of repeating the task every day.


## 0.156.0 — 2026-10-25

> - New: choose what a large card shows. Settings has a Large cards show section with a tick box for each detail and button: goal, flags, due date, assigned to, waiting on, start date, repeats, the Updated or Completed line, attachments, sub-tasks, and the flag, email and calendar buttons.
- Untick what you don't need and every large card leaves it off straight away. It is still on the task screen and in the right-click menu.
- Compact cards and narrow columns are unchanged, and the move buttons along the foot of each card keep their own Hide Buttons switch.
> - Improved: Settings is now in three tabs, Board, General, and Data and files, and the window is wider, so nothing needs scrolling through. Every option is still there; Compact buttons moved to the Board tab, and the typing options have their own heading on the General tab.


## 0.155.1 — 2026-10-24

> - Maintenance: internal improvements to keep the app reliable and easy to update; no change to how the app looks or works.


## 0.155.0 — 2026-10-24

> - New: Email... in the Report Builder and in Quick Report opens a new email with the report attached as a PDF. You choose who it goes to, and nothing is sent until you send it.
- With classic Outlook the PDF is attached for you. With another email app, a folder holding the PDF opens beside the email, ready to drag in.
- The Privacy Note now mentions emailing a report alongside emailing a task.
> - Improved: on the Timeline, a task's line now runs exactly from its start day to its due day, in Week and Month view as well as Day view. It sits under the task's box, with a tick at the start and an arrow at the due date. Before, the line began at the next column, so a task starting mid-week looked as if it started the week after.
- A task that starts and finishes within one week or month now gets its line too.
- The printed Timeline shows the same lines.
> - Improved: on the Timeline, a goal's dashed target line now begins at the goal's start date instead of the left edge. A goal with no start date still begins at the left.


## 0.154.0 — 2026-10-23

> - New: the Timeline filter can also limit what is shown to chosen projects and goals. A project or goal that is not ticked is left off the Timeline completely, with its target and milestones, not only its tasks.


## 0.153.3 — 2026-10-23

> - Fixed: on the Timeline, the words beside a milestone could be hidden behind a task. Each row with milestones now has its own strip under its tasks for them, on screen and in print, and in print a long word is cut where the next milestone begins.


## 0.153.2 — 2026-10-23

> - Fixed: the green Mark as Done check did nothing when the task had been opened from the Timeline. It now finishes the task there too, with the same questions as on the board, and the Timeline updates.


## 0.153.1 — 2026-10-23

> - New: add a task without leaving the Timeline: New Task... on its toolbar (or Ctrl+N), or right-click a project or goal and choose New Task Here to start in it. The Timeline updates when the task is saved.


## 0.153.0 — 2026-10-23

> - New: the Timeline has a Filters button to show only chosen people, priorities or flags. The choice is remembered, and a filtered Timeline says so when printed.
> - New: projects can have a start date, a target date and milestones, just as goals can. Set them in Manage Projects or by right-clicking a project on the Timeline; the Timeline draws them when grouped by project.
> - New: Save As in the Timeline preview saves the pages as a PDF, or as PNG pictures, on the paper chosen, to share.
> - Improved: the task window has Goal beside Project at equal width, with a full-width dates box and evenly spaced field labels.


## 0.152.0 — 2026-10-23

> - Improved: on the Timeline, arrows, bars, targets and milestones now line up with their exact day inside a week or month column, instead of the column's edge.
> - New: Week view shows a light line for each day, with the days named under the dates; Month view shows a light line for each week, with each Monday's date. The lines between weeks and months are a little heavier.
> - New: a blue line marks today on the Timeline, on screen and in print.


## 0.151.0 — 2026-10-23

> - New: goals can have a start date as well as a target date. Manage Goals is wider, with each goal on a single row: name, Active, start date, target date, Milestones and Delete.
> - Improved: on the Timeline, grouped by goal, a goal's bar begins at its start date when that is earlier than its first task.


## 0.150.1 — 2026-10-23

> - Fixed: a word in the spelling dictionary with a capital letter inside it, such as "PayWorks", was still underlined as misspelled.


## 0.150.0 — 2026-10-23

> - New: goals can have milestones, each a description and a date. Add them from Manage Goals; on the Timeline, grouped by goal, each appears as a teal vertical line on the goal's row with its description beside it.
> - New: right-click a project or goal on the Timeline to rename it, edit a goal's milestones, or open its Manage list.
> - Improved: the Timeline remembers which projects and goals have been opened to show their tasks.
> - Improved: the mouse wheel changes a goal's target date, as it does in other date boxes.
> - Fixed: a word added to the spelling dictionary was still underlined when it appeared elsewhere with different capitals, such as at the start of a sentence.


## 0.149.0 — 2026-10-22

> - New: the Timeline's Month view can show 3, 6, 9, 12, 18 or 24 months. Pick the number beside Month view; it is remembered.
> - New: printing the Timeline offers a choice of paper (Letter, Legal, Tabloid, A4 or A3) and Landscape or Portrait. The pages are laid out for that paper, the printer is asked for it, and the choice is remembered.


## 0.148.1 — 2026-10-22

> - Improved: on the Timeline, a goal's target date now has a dashed line running from the left edge to its diamond, so the distance to the target can be read at a glance. When the target is later than the dates showing, the line runs to the right edge and ends in an arrow, and the goal keeps its row. It prints too.


## 0.148.0 — 2026-10-22

> - New: goals can have a target date, set in Manage Goals. Clear removes it again.
> - New: when the Timeline is grouped by goal, the target appears as a diamond on the goal's row. If the goal's open tasks run past it, the bar turns red from the target onward and the row says how far past it they end.


## 0.147.0 — 2026-10-22

> - New: the Timeline has a Month view, showing six months at a time with one column per month.
> - New: a Summary view on the Timeline shows one bar per project, running from the first to the last date of its open tasks, with how many are open, overdue and undated. Click a project to show its tasks.
> - New: the Timeline can group by goal as well as by project.
> - Improved: the Timeline opens in Summary view and remembers the view and grouping last used.


## 0.146.0 — 2026-10-21

> - New: when a task is open for editing, a large green check mark beside Save & Close saves any changes and finishes the task in one click.


## 0.145.0 — 2026-10-20

> - New: right-click a task, or a selection of tasks, and choose Goal to give it a goal or clear it.
> - Improved: the goal line on a large card can be clicked to pick a different goal, like the project. A task without a goal shows "Goal: none" there to click.


## 0.144.0 — 2026-10-17

> - Improved: when a newer version is found, an Update Version button now appears at the bottom of the button column, beside Close. It opens the notice with what is new and a button to get it. It takes the place of the Get Update button in About, and is not shown when you are up to date.
- Checking for updates from About also brings the button up when it finds one.


## 0.143.0 — 2026-10-17

> - New: when a newer version is found, a Get Update button appears in About, to the right of Close. It opens the download page, and is not there when you are up to date.


## 0.142.1 — 2026-10-17

> - Maintenance: internal improvements to keep the app reliable and easy to update; no change to how the app looks or works.

## 0.142.0 — 2026-10-17

> - New: Mark as Done at the top of a task's right-click menu. With several tasks selected, Mark All as Done. It works like the check mark button, prompts included.
> - Improved: the buttons on each task card are a little smaller, so cards take less room while the buttons stay easy to see.
> - Improved: pointing at a button on a task card outlines it in dark blue, so it is clear which one a click will press.
> - Improved: every entry in the task right-click menu has its own underlined letter, so pressing a letter always does what it says. Before, Set Due Date and Delete, and three other pairs, shared one.


## 0.141.0 — 2026-10-16

> - New: your own spelling dictionary. Right-click a word that is flagged as misspelled and choose Add to Dictionary, and it is never flagged again, in any task, the next time you open it or the next time you start the app.
> - New: Settings lists the words you have added, one per line, so you can add several at once or take one out to have it flagged again. The words are kept in the task file, so every PC that uses it has them.
> - Improved: the right-click menu on a flagged word keeps the suggestions and Ignore All, and adds the editing commands, in the same menu.
- It works in the task, notes and sub-task boxes and in Quick Add.
- A word added in lower case is accepted in any capitals; one added with a capital is accepted as written.
- Ignore All still only lasts while that box is open.

## 0.140.1 — 2026-10-16

> - New: Copy Link on a task's right-click menu copies the link to that task, to paste into a note, a chat or an email. Clicking it opens the task in the app.

## 0.140.0 — 2026-10-16

> - New: an Outlook event made with Schedule in Outlook now has an Open in Kanban Task Board link. Clicking it opens the app, or brings it forward, and shows that task, highlighted and open for editing.
> - New: emails about a task carry the same link, and a group email links each task by its title.
> - Improved: a link to a task that has since been archived or deleted says so, with the date, and a link into a different task file says that instead.
> - Improved: every task now has a permanent ID of its own from the moment it is created, which is what the link is made of. Tasks that already exist are given theirs once, after a backup.
- If filters were hiding the task, they are cleared so it can be seen.
- The link works on a PC that has the app installed, for the task file it came from. The Test version uses its own link type, so the two never open each other's tasks.
- Outlook may ask before opening a link of this kind the first time.
- Earlier versions of the app show a warning before opening a task file that has these IDs.

## 0.139.1 — 2026-10-16

> - Fixed: auto-correct now works however text reaches the task and notes boxes, including the Windows touch keyboard, text suggestions, dictation and pasting, not only keys typed one at a time. A word such as one of your own corrections is replaced as soon as a space or punctuation mark follows it.
- Opening a task never changes its title: auto-correct only acts on what is typed or pasted into the box.

## 0.139.0 — 2026-10-16

> - New: a task sent to someone can now be sent back. A task you receive remembers who sent it; right-click it and choose Send Back, or use Send Back on the task screen, to email it to them with its status. Their copy is updated when they import it.
> - New: finishing a task someone sent you offers to email them that it is done. This can be switched off in Settings.
> - Improved: a returned task that has changed in both places is no longer overwritten. You are asked to use theirs, keep yours, or keep both, with the differences listed.
> - Improved: a task's status follows its column, not what each person has called it, so a task moved to In Progress arrives in In Progress even where that column has been renamed.
> - Fixed: your own auto-correct entries are now saved as you type them, and a slip at the very end of the task box is corrected when you save or click away.
- A task that comes back identical, or unchanged since you sent it, leaves your own newer edits alone.
- The sender's name and email come from Settings, Your Details, and are sent in the task's Excel file only when filled in.
- Earlier versions of the app show a warning before opening a task file that holds this information.

## 0.138.0 — 2026-10-16

> - New: a task's Website field is now Link, and it can open a file or a folder as well as a web address or an email address. Choose Browse, drag a file or folder onto the box, or paste its path, then click Open.
> - Improved: programs and scripts, such as .exe, .bat and .ps1 files, can never be used as a link, so a task received from someone else cannot start one. A link to a network location asks before it opens.
- A file opens in the app Windows uses for that kind of file, and a folder opens in Explorer.
- A path copied with Explorer's Copy as path, or a file:// link, is tidied into a plain path.
- If a file or folder cannot be found, for example because it is on another PC, a message says so and shows the path.
- Earlier versions of the app show a warning before opening a task file that holds a file or folder link.

## 0.137.0 — 2026-10-15

> - New: a recurring task can repeat every day within part of each month, then wait for the next month. Choose Days of month under Recurring, then the days: for example days 5 to 12, or working days 1 to 10.
> - New: working days count Monday to Friday from the start of the month, so working days 1 to 10 always means the first ten, whatever dates they fall on.
- Finishing one day's task brings back the next day. A task that falls behind comes back for today rather than for each missed day.
- The number of times becomes a number of months: for 6 months, then it stops.
- In a short month the days stop at the month's end, and a month the chosen days do not reach is skipped.
- Public holidays are not known, so they count as working days.
- Earlier versions of the app show a warning before opening a task file that uses this.

## 0.136.0 — 2026-10-14

> - New: auto-correct in the task and notes boxes. Common typing slips, such as teh or tomorow, are corrected as each word is finished, and Ctrl+Z straight afterwards puts back exactly what was typed.
> - New: in Settings, auto-correct can be turned off, and your own corrections can be added, one per line, for example kbp = Kanban Program.
- Only whole words are corrected, never part of a web address, email address, file path or number.
- Capitals are kept: Teh becomes The, and TEH becomes THE.

## 0.135.3 — 2026-10-13

> - Improved: the Licence Agreement opens with the main points in plain language: the beta may contain errors, your tasks are kept only on your PC so backups are your responsibility, and the limit on our liability.
- The data section now says what the app sends over the internet, and that data can be lost through a fault, a computer failure or a moved or synchronised folder.
- The warranty and liability sections say what the beta risk means in practice, and that the liability limit works out to CAD $50 while the beta is free.


## 0.135.2 — 2026-10-13

> - New: a small Beta label beside the title at the top of the board. Point at it for a reminder of the beta terms.
> - Improved: Setup now shows clearly that this is a beta, in its title bar, on its Welcome and Finished pages, and in the Windows list of installed apps.
- The Welcome page explains that the beta is free, may contain errors and may change between versions, and suggests keeping a backup of your task data.


## 0.135.1 — 2026-10-13

> - Improved: the Licence Agreement now sets out the beta terms. The beta is free, and a version you have installed keeps working when the beta ends.
- Later versions may need a paid licence. This will be announced on the download page before it happens.
- To share the app, please send people to the download page rather than passing on the installer, so each person gets the current version.
- Feedback and ideas you send may be used to improve the app.


## 0.135.0 — 2026-10-13

> - New: a Help button at the bottom left of every working window, the place Windows puts it: the task window, Archived and Deleted Tasks, Import Tasks, Imported Tasks, the Dashboard, Timeline, Reminders, Quick Report, Report Builder, the report preview, Settings, and the Manage windows for priorities, templates, Waiting On answers, custom filters and the other lists. It opens Help at the section about that window.
> - New: F1 opens Help from every window, at the section about that window. Before, it worked on the board and four of the windows.
> - Improved: in the Manage Templates and Manage Waiting On windows the Delete button now sits beside Help at the left, away from Close.
> - Improved: every Close, Cancel and Exit button's tooltip says that Esc does the same.


## 0.134.1 — 2026-10-12

> - Improved: tooltips now wrap into a few short lines instead of one long one, and stay up long enough to read.
> - Improved: every button that does more than its label says now has a tooltip, including the Report Builder, Settings file and backup buttons, Import Tasks and the date helpers in the task window.
> - Improved: Help has a new look, with a header, a Quick keys table and What's New as a tab beside How it works. After an update it opens on What's New.
- Help now describes Semi-Monthly as it works: a day in the first half of the month pairs with the same day plus 15, a later day with the same day less 15, and a month's last day with the 15th.
- Import Tasks names the required column Title, as the template does.
- Tooltips use the same words everywhere: tasks rather than cards, person rather than assignee, and the shortcut in brackets at the end of the first sentence.
- The Reminders button says it opens Reminders, rather than reading like a filter.

## 0.134.0 — 2026-10-12

> - Improved: every window now lays out its buttons the Windows way. The main action comes first and Cancel or Close is always the last button on the right, so the button you reach for is in the same place in every window.
> - Improved: buttons that act on the content, such as Reactivate, Copy, Report a Problem and the task actions Save as Template, Email and Schedule, now sit on the left of the footer, away from the main action and Cancel.
> - New: F1 opens Help from the board and from the task, report, timeline and settings windows, alongside Alt+H on the board.
> - New: more of the keys Windows users expect. Ctrl+S saves and closes the task and settings windows, Ctrl+F jumps to the Keyword filter, and Delete removes the picked cards after asking.
> - New: Alt plus an underlined letter presses that button in a window, and the message boxes underline a letter on each of their buttons.
> - New: the Help screen now lists every shortcut in one place.
- F2 renames and Delete deletes in the Manage Templates list, as they already did for priorities and Waiting On answers; F2 also renames a custom filter slot.
- In the Timeline, the Left and Right arrows move a period and Home returns to today.
- Tooltips show each shortcut beside the button it belongs to.
- In the manage-list windows the closing button now says Close, since every change there is saved as it happens.
- In Manage Custom Filters, Apply is now Use on Board, which is what it does.
- In Imported Tasks the closing button is now Cancel, since unsaved edits are not kept; it still asks before discarding them.

## 0.133.2 — 2026-10-10

> - Improved: the small buttons on each card are larger, with clearer icons and a defined edge, so they are easier to see and to click. This covers the move letters, Done and Delete along the bottom, and the flag, email and schedule buttons on the right.
> - Fixed: the buttons down a card's right side now line up with the priority badge above them.
> - Improved: in the button column, New Task now sits at the end of the sort row, and Undo at the end of the row below it.

## 0.133.1 — 2026-10-10

> - Maintenance: internal improvements to keep the app reliable and easy to update; no change to how the app looks or works.

## 0.133.0 — 2026-10-09

> - New: email a whole project's tasks at once. Right-click any task and choose Email All Tasks for its project to send every open task of that project in one email.
> - New: email a group of tasks. Select several tasks with Ctrl+click, right-click them, and choose Email These Tasks.
> - New: the email lists the tasks in a table and attaches one Excel file holding all of them, which the recipient imports in a single step. Sent back after changes, they update the original tasks instead of adding copies.
- The email is addressed to everyone assigned to the tasks who has an email address, and can be changed before sending.
- Tasks already in Done are left out of a project's email.
- Files attached to the tasks are not included in a group email; each task can still be emailed on its own with its files.
- Each task remembers being emailed, and with how many other tasks.

## 0.132.0 — 2026-10-09

> - New: task columns can now be as narrow as 160 pixels, to fit the whole board on a small screen. In Settings, set the narrowest a fitted column can get; the standard is still 240.
> - New: in a narrow column, cards show less so what remains stays readable: their buttons go onto two rows, and the goal, flags, attachments, Updated line and side buttons are left off.
> - New: a Hide Buttons button in the button column (Alt+U) takes the buttons off every card for a cleaner board. Everything they do is still on a card's right-click menu.
- The fixed column width, used when columns are not fitted to the window, can also go down to 160 pixels.
- Dates and other details on a card now wrap onto a second line instead of being cut off.

## 0.131.0 — 2026-10-09

> - New: Schedule in Outlook puts a task in your calendar as an appointment, with its details and attachments. Find it on the task's right-click menu, as a calendar button on large cards, and as Schedule on the task screen.
> - Improved: each task in a Task Due Now alert has its own Snooze button, so one task can be snoozed while the others stay listed. Snooze All still snoozes them together.
> - Improved: the two choices when deleting a recurring task are now clearly different: blue keeps the series going and red ends it, each with its explanation on the button.
> - New: a Clear button beside the due time on the task screen removes the time and its alert, keeping the due date.
- The appointment goes at the task's due time for half an hour, or all day on the due date when there is no time, and opens for review: nothing is saved until it is saved in Outlook.
- On the task screen, Schedule uses the title, due date and time as they are on screen, even before saving.
- Without classic Outlook, the appointment opens as a calendar file in the calendar app set up on the PC.
- The task screen shows when the task was last scheduled, and for when.

## 0.130.0 — 2026-10-08

> - New: statistics reports now include charts, each with a line explaining how to read it: tasks finished on time against late, how long finished tasks took, finished and open tasks for each project or person, tasks added against finished week by week or month by month, and the typical days tasks spend in each column.
> - New: an Include charts option in the Report Builder, for a report with the tables only.
> - Improved: a long statistics report title now fits in the report's heading instead of being cut short.
- Charts are drawn in colours that stay distinguishable for people with colour blindness, and print and save to PDF exactly as they appear in Preview.
- The week-by-week and month-by-month table now shows how much the backlog grew or shrank in each period.

## 0.129.0 — 2026-10-08

> - New: statistics reports. In the Report Builder, choose Statistics to see, for any period, how many tasks were added and finished, how many were finished on time, how many days tasks typically take, and how many are open or overdue now.
> - New: statistics can be broken down by project, person, priority or goal, shown week by week or month by month, and include how long tasks spend in each column on the way to Done.
> - New: statistics reports use the same filters as task lists, can be saved as views and run from Quick Report, and print or save as a PDF.
> - New: a set of standard reports, ready to run from Quick Report: Overdue and Due Today, Due Within a Week, Open Tasks by Person, Open Tasks by Project, and three statistics reports. They can be changed or deleted like your own.
- A saved statistics view keeps its period rather than its dates, so Last month is always last month.
- Typical days are the middle value, so one long-forgotten task does not skew them.

## 0.128.1 — 2026-10-07

> - Improved: when you edit a task, the button that saves your changes and closes the window now says Save & Close.
> - Improved: when moving a task into Waiting asks what it is waiting on, the way out is now Skip, since the task still moves; it just isn't given an answer. Setting Waiting On from a card's menu still offers Cancel.
> - Improved: on the Timeline, a task's arrow now runs to the end of its due day and stops against a short upright line, so it is clear the task takes up that whole day. This applies to the printed Timeline too.
> - Fixed: on a task that has been emailed, a long "Emailed ..." line at the bottom of the task window now ends in "..." instead of running under the buttons.

## 0.128.0 — 2026-10-06

> - New: when you update, Setup now shows what has changed since the version you have, on a What's New page after the welcome page, so you can see what is new before installing.

## 0.127.2 — 2026-10-05

> - Maintenance: internal improvements to keep the app reliable and easy to update; no change to how the app looks or works.

## 0.127.1 — 2026-10-04

> - Maintenance: internal improvements to keep the app reliable and easy to update; no change to how the app looks or works.

## 0.127.0 — 2026-10-02

> - Improved: importing a task you already have now updates it instead of adding a second copy. A task emailed to someone, changed by them and emailed back updates the original on your board.
> - Improved: before importing, the list of tasks shows which ones will update a task you already have.
- Emailed tasks carry a Task ID in their Excel file, given the first time each task is emailed. Leave this column as it is.
- Importing the same email twice no longer gives two tasks.
- A task you have since archived or deleted is imported as a new task.
- Undo after an import puts updated tasks back as they were.
- Once a task has been emailed, earlier versions of the app show a warning before opening the task file, as they do after other newer features have been used.

## 0.126.0 — 2026-10-02

> - Improved: an emailed task now carries the whole task. The Excel file attached to the email includes whether it repeats and how many times are left, its due time, notes, sub-tasks, flags and website, and importing it puts all of these on the recipient's board.
> - Improved: a repeating task imported this way carries on repeating on the recipient's board.
> - Improved: the email itself now also lists who the task is assigned to, how it repeats, and its website.
- The Excel import template has new optional columns for these: Due Time, Repeats, Repeat Times, Flags, Website, Notes and Sub-tasks. Sub-tasks go one per line in their cell, with [x] at the start of any already done.
- Files made by earlier versions import exactly as before, and earlier versions can still import the new files, leaving out the columns they do not know.
- For safety, a website in an imported file is kept only if it is a web or email address.

## 0.125.0 — 2026-10-02

> - New: while the board is filtered, a line under the title at the top says what is filtering it and how many tasks are showing, for example "Today · Priority: High · 3 of 40 tasks".
- Every kind of filter is named: the Today, Tomorrow, Within a Week, No Due Date and Waiting On buttons, the due date range, project, priority, who, goal, flag, waiting on and keyword, and whether future tasks are hidden.
- When the board matches one of the saved custom filters, the line names it with its Alt key.
- Point at the line for the full list and how to clear it. The line disappears when nothing is filtering.

## 0.124.0 — 2026-10-02

> - New: Start when Windows starts, in Settings under Startup, opens the app each time you sign in to Windows. It is set on each PC separately, and uninstalling the app turns it off.

## 0.123.0 — 2026-10-01

> - New: a task now remembers each time it is emailed. Open the task and the line under Last updated says when it was last emailed, to whom, and how many times; point at it for the full list, including whether it opened in Outlook or another email app.

## 0.122.0 — 2026-10-01

> - New: if the app is running when an update is installed, Setup offers to close it and carry on. It will not close the app while a task is being added or edited, or while something is typed into Quick Add; finish that first, then click OK.
> - Improved: over any calendar, the mouse wheel moves between months, including the calendar on a card's due date and in the right-click menu.

## 0.121.1 — 2026-10-01

> - Improved: in a card's right-click menu, pointing at Set Due Date now opens the month calendar beside it straight away, the way Move To and Priority open, with no extra click.

## 0.121.0 — 2026-10-01

> - New: Set Due Date in a card's right-click menu opens a month calendar: click a day, Today, or Clear Due Date. With several cards picked, it sets them all at once.
> - Improved: clicking the due date on a card now opens the same month calendar, in place of the small date box.

## 0.120.2 — 2026-10-01

> - Improved: keyboard shortcuts in tooltips, such as Ctrl+N or Alt+B, are now shown in bold, so they are easy to spot.
> - Improved: tooltips now open to the right of the mouse pointer instead of over what you are pointing at. Near the edge of the screen they open to the left or above instead, so they always stay in view.
> - Improved: the Settings window can now be resized. Make it shorter and the settings scroll while the buttons stay in view; make it wider to spread them out. It opens at the size you last left it.

## 0.120.1 — 2026-09-30

> - Fixed: the buttons at the bottom of Settings, Report Builder and About stay on screen whatever the screen size. The content scrolls; the buttons do not.
> - Improved: no window can now open taller or wider than the screen it is on, or hang off its edge.

## 0.120.0 — 2026-09-30

> - New: drop an Excel file on the Import Tasks window to import it. It can come from a folder or straight out of Outlook, as the attachment itself or as the whole email, in which case the Excel file attached to it is used.
> - New: before anything is imported, the tasks found are listed for confirmation, whether the file was dropped or chosen.
- A task emailed from the app comes with an Excel file attached, so the person receiving it can drop that email onto Import Tasks to add the task to their own board.
- Anything dropped that is not an Excel file is left out and named, so it is clear why it was not imported.

## 0.119.0 — 2026-09-30

> - New: priorities can be changed. Add priorities such as Urgent or Someday, rename the existing ones, put them in any order, and choose each one's colour.
> - New: the letters on each card's move buttons now follow the column names, so renamed columns get matching buttons. Done keeps its tick.
> - New: Use GTD Names, in Settings, renames the columns to Inbox, Next Actions, In Progress, Waiting and Done in one click. Use Standard Names puts the original names back.
- Open the priority list by clicking the Priority label beside the filter list, from Settings, from the + beside Priority on the task screen, or under Priority when right-clicking a card.
- Renaming a priority rewords every task that has it, including archived tasks, along with task templates, custom filters and saved report views.
- The order of the list is the order used by menus, the filter list, reports, the Dashboard and Sort by Priority.
- Each priority's colour is used for its badge on cards, in Reminders, on the Timeline and on the Dashboard. The eight colours on offer were chosen to stay distinguishable for people with colour blindness.
- One priority is the default that new tasks start with; any of them can be made the default.
- Deleting a priority moves its tasks to the default priority.
- Quick Add accepts any priority by the start of its name, such as !urgent or !u.
- Excel import templates list the current priorities, and an imported priority that is not on the list becomes the default.
- Once the priority list has been changed, an older version of the app opening the same task file warns that it should be updated.
- If two column names start with the same letter, the later column takes another letter from its name.
- Improved: in Settings, Backups now sits beside Data Storage.

## 0.118.1 — 2026-09-30

> - Improved: for your safety, opening an attachment that is a program or script (such as an .exe, .bat or shortcut) now asks first, so a task file shared by someone else can't run a program with a single click. Documents and pictures open as before.

## 0.118.0 — 2026-09-29

> - New: a Waiting filter in the sidebar, between Flag and Keyword, lists who or what your tasks are waiting on, so you can show just the tasks waiting on one of them.
> - New: the Waiting filter also offers Any (every waiting task) and Unassigned (tasks not waiting on anything), and works together with your other filters.
- Click the Waiting label to manage the Waiting On list.
- The filter is remembered with the rest of your view, saved in custom filters, and reset by Clear Filters.

## 0.117.4 — 2026-09-29

> - Fixed: on the task window, the repeat pattern box and the "for ... times" box beside Recurring task are no longer cut off at the right edge.

## 0.117.3 — 2026-09-27

> - Improved: the Website button on the About screen now opens the app's own page on hillierconsulting.ca, rather than the home page.

## 0.117.2 — 2026-09-27

> - Improved: the small maple leaf beside "Designed in Canada" is now the maple leaf from the Canadian flag, so it looks clean and recognisable at its small size.

## 0.117.1 — 2026-09-27

> - Improved: the version number, copyright and "Designed in Canada" are back at the bottom left, under the buttons and beside the About link, and now stay in view without scrolling the button column.

## 0.117.0 — 2026-09-27

> - Improved: the task file now enforces the links between tasks and their columns, projects, goals, people, flags, sub-tasks and attachments, so nothing can be saved that points at something that no longer exists.
> - Improved: the first time this version opens a task file it takes a backup of the file, kept in the Backups folder and never removed by the usual tidy-up, then brings the file up to the new structure and clears out any stray references left behind by earlier versions.

- If the backup cannot be made, or the file has already been used by a newer version, the file is left exactly as it was and a message says so when the app starts.

## 0.116.6 — 2026-09-27

> - Maintenance release: internal changes to the app's code layout, with no change to how it looks or works.

- The backup taken when the app closes is now made through SQLite's own backup method, so the copy is consistent even if something else has the file open at the time.
- Under the hood: the app project moved into a src folder with a solution file; the app now stays open until the board is showing; the copyright year is taken from the clock; formatting settings were added.

## 0.116.5 — 2026-09-27

> - Improved: What's New now leads each update with a short summary of what changed.
> - Improved: the version and copyright at the foot of the button column now read more plainly.

- The copyright now includes the year, here and at the foot of every window.

## 0.116.4 — 2026-09-27
- Improved: an About link now sits at the foot of the button column, between the version number and the copyright. It opens the version, licence, privacy and support details in one click

## 0.116.3 — 2026-09-27
- Improved: new contact addresses. Support requests and problem reports now go to support@hillierconsulting.ca, and general questions to info@hillierconsulting.ca. Both are shown in About, Help, the licence agreement and the privacy note, and Report a Problem sends to the support address

## 0.116.2 — 2026-09-26
- Fixed: on the printed Timeline, a task title containing a line break now prints on separate lines, with the task box sized to fit. Previously the text could overlap the line below it

## 0.116.1 — 2026-09-26
- Improved: the Help screen has been rewritten as short, one-line points, grouped under clear headings, so every topic is quicker to scan and easier to follow

## 0.116.0 — 2026-09-26
- Improved: every message in the app has been reviewed and rewritten to be shorter and clearer. Each one opens with the point in bold, followed by what to do next
- Improved: messages now appear in the app's own window, in light or dark mode to match the board, instead of the plain Windows message box. File paths and error details sit in a box of their own where they can be selected and copied
- Improved: buttons now say what they do, such as Delete, Replace It or Restart Now, instead of Yes and No
- Improved: when a question would delete or replace something that cannot be undone, the main button is red and pressing Enter keeps things as they are. Deleting a task, which Undo can bring back, still works with Enter as before

## 0.115.0 — 2026-09-24
- Improved: the Dashboard now opens at the size and position it was last left in, including full screen. If that position is no longer on a screen, it opens over the board instead

## 0.114.2 — 2026-09-24
- Fixed: in the Waiting On box, the list of earlier answers could cover the Cancel and Save buttons and stop them being clicked. The earlier answers now appear inside the Waiting On window, under where you type, so the buttons are always within reach and Esc cancels straight away

## 0.114.1 — 2026-09-24
- Maintenance: internal improvements to the app's code for reliability and easier future updates. There is no change to how the app looks or works

## 0.114.0 — 2026-09-24
- Improved: a redesigned Dashboard. Each chart sits on its own card with stronger, clearer colours, tuned separately for light and dark mode and chosen to stay distinguishable for people with colour blindness. Every bar shows its numbers when you hover over it
- New: Completed per Week, showing how many tasks were finished in each of the last 12 weeks, including tasks since archived
- New: Open Tasks by Last Update, showing how long open tasks have gone without a change so that stalled work stands out
- New: Waiting On and Done in 7 Days tiles alongside the existing totals
- Improved: projects and people are now shown as horizontal bars, so long names read in full and every project fits without wrapping. People's bars show their open tasks by column

## 0.113.1 — 2026-09-23
- Improved: task columns are never narrower than 240 pixels, so the quick buttons on every card always show in full. This applies whether the columns fit the window or use a fixed width
- Improved: a project name too long for its card now ends in "…" instead of being cut off

## 0.113.0 — 2026-09-23
- New: the task columns now fit the window. They share the width of the board evenly, resize with the window, and widen to use the space when the button column is hidden. On a narrow window the columns keep a sensible minimum width and the board scrolls sideways
- To use a fixed column width instead, untick "Fit task columns to the window width" in Settings and enter the width in pixels

## 0.112.0 — 2026-09-23
- New: right-click an attachment in the task screen to open it, show it in its folder, copy it, copy its path, save a copy elsewhere, or remove it. A copied attachment pastes into a folder, an email or a chat, and a copied picture also pastes straight into Word or Paint
- Fixed: cards could extend under a column's scrollbar, cutting off their right edge, after the scrollbar appeared or the column width was changed

## 0.111.0 — 2026-09-23
- New: recurring tasks can stop after a set number of times. When Recurring is ticked, a box under the repeat pattern takes how many times the task should happen in all, counting the first. Each new occurrence counts down, and the last one creates no more. Leave the box empty to keep the task repeating until it is deleted
- The card shows how many occurrences are still to come, for example "Repeats Weekly · 3 more", or "last one" on the final occurrence
- Task templates and duplicated tasks keep the number of times

## 0.110.2 — 2026-09-22
- Improved: in Report Builder, after loading a saved view, Save View now starts with that view's name. Keep the name to update the view with what is on the screen (the app asks first), or type a different name to save it as a new view

## 0.110.1 — 2026-09-22
- Improved: in Report Builder, a line under the From and To dates now says what a saved view will keep for each: "today" (which moves with the calendar each time the report runs) or a fixed date picked from the calendar
- The Quick Report and Timeline buttons have swapped places, so Quick Report sits beside Report Builder

## 0.110.0 — 2026-09-21
- New: Quick Report. Click the Quick Report button (or press Ctrl+Shift+P), pick a saved report view from the list, and choose Preview, Print or PDF. The line under the list says what the report will cover, and the view you ran last is remembered
- New: report dates that mean "today". The Today buttons beside the From and To dates in Report Builder now save as "today" rather than a fixed date, so a saved view stays current however long ago it was saved. Right-click a Today button for a date so many days from today, for example 7 days from today for a week-ahead report
- Views saved before this version keep their fixed dates and run as before
- New: a small maple leaf and "Designed in Canada" in the corner of the main screen and on the About screen

## 0.109.1 — 2026-09-21
- Fixed: in the Who list on the task screen, pressing Space immediately after typing a name now ticks the highlighted person. Previously the tick was ignored unless there was a pause of a second after typing

## 0.109.0 — 2026-09-21
- New: type to find a person. In the task screen, select the Who box and start typing a first name or surname; the list opens and jumps to that person. Press Space to tick them, and Enter or Esc to close the list. The Project, Priority and Who filter lists on the board also jump to a name as it is typed
- Improved: compact cards now keep the "Waiting on" line, so it stays clear why a task is not moving
- Fixed: adding a person, project, goal or flag under a name that already exists no longer creates a duplicate, which could then cause an error. The existing entry is used instead, and is made active again if it had been made inactive. Renaming an entry to a name already in use is refused
- Fixed: task files that already contain a duplicated name open and work normally; the spare entry can be removed from its Manage screen
- Fixed: double-clicking the text of a task in the Reminders list opens the task instead of showing an error

## 0.108.0 — 2026-09-21
- New: Compact buttons, in Settings. It makes the button column narrower and shorter, which suits a smaller screen: the buttons are lower, the large buttons in the lower half are brought down to the same size as the rest, and there is less padding
- The text stays the same size in compact mode, so nothing becomes harder to read. The From and To date boxes stack one above the other so that full dates still fit
- Compact buttons works alongside hiding the button column (Alt+B); use either or both

## 0.107.1 — 2026-09-21
- Fixed: when two PCs share one task file, each PC now runs its own daily check for a newer version. Previously a check made on one PC could stop the other from checking, so a PC that needed an update might never be told
- Fixed: on PCs that share a task file, the What's New screen is now shown once on each PC after it is updated, instead of reappearing when switching between PCs on different versions
- Improved: using Check for Updates in About no longer postpones the next automatic check

## 0.107.0 — 2026-09-21
- New: the button column can be hidden to give the board the full width. Click Hide at the top of the column, or press Alt+B; it shrinks to a thin strip at the side. Click the strip, or press Alt+B again, to bring it back
- While the buttons are hidden, the strip shows a note such as "3 hidden by filters" whenever filters are keeping tasks off the board
- Your choice is remembered between sessions, and every keyboard shortcut keeps working while the column is hidden
- Improved: each column heading now has a line beneath it, separating the heading from the tasks below. The heading stays in place while the tasks scroll

## 0.106.0 — 2026-09-20
- New: a Waiting On List screen for looking after the answers suggested in Waiting On. Open it from Manage list in the Waiting On prompt, from List beside the Waiting On box on the task screen, or by right-clicking the Waiting On button
- Add answers ahead of time, rename them, or delete the ones you no longer need. Each answer shows how many tasks are currently waiting on it
- Renaming an answer also rewords it on every task that uses it, so a spelling mistake can be corrected everywhere in one step
- Deleting an answer that tasks still use asks whether to clear it from those tasks too. Undo reverses any change made to tasks

## 0.105.0 — 2026-09-20
- New: Waiting On remembers your earlier answers. The Waiting On prompt lists your recent answers as soon as it opens, narrows the list as you type, and fills in the closest match ahead of the cursor
- Press Enter to save what is in the box. Keep typing to replace a suggestion, press Backspace to remove it, use the Down and Up arrows to move through the list, or click an answer to take it
- The Waiting On box on the task screen offers the same suggestions once you start typing
- Answers are remembered even after the task they belonged to is finished. To stop one being suggested, highlight it with the arrow keys and press Shift+Delete

## 0.104.2 — 2026-09-20
- Improved: in light mode, the panel behind the button column is now a soft blue-grey, so every button stands out clearly against it. Dark mode is unchanged

## 0.104.0 — 2026-09-20
- New: update notices. When a newer version is released, the app tells you what is new in it and offers a button that opens the download page. Nothing is downloaded or installed unless you choose to
- The check runs at most once a day when the app starts, and sends only the app's name and version number. It can be turned off in Settings, and About has a Check for Updates button for checking at any time
- Remind Me Later postpones the notice to the next day; Skip This Version hides it for that version only
- New: a Licence Agreement and a Privacy Note, both available from the About screen. The installer now shows the Licence Agreement before installing
- The Privacy Note confirms how the app has always worked: your tasks, notes and attachments are stored only on your own PC, with no account, no cloud storage and no usage tracking
- About now shows the support email address

## 0.103.0 — 2026-09-20
- New: shared tasks. A task can now be assigned to more than one person. Open the Who list on the task screen and tick everyone involved; the first person ticked is the lead, and "make lead" changes that at any time
- Cards list everyone assigned to a task, lead first. Clicking the Assigned line, or Assign To in the right-click menu, adds or removes one person without affecting the others
- The Who filter shows a shared task when any of its people is selected, and Sort by Who orders tasks by their lead
- Email This Task is addressed to everyone on the task who has an email address
- Reports grouped by Who list a shared task under each of its people, with a note naming the others it appears under. The Dashboard's Who chart counts shared tasks the same way
- Excel import accepts several names in the Who cell, separated by semicolons (for example: Sam Lee; Priya Patel). The task file attached to a task email lists everyone in the same format
- With several tasks selected, Assign To adds a person to all of them or removes that person from all of them, and Unassigned clears everyone
- Duplicated tasks, the next occurrence of a recurring task, and task templates all carry the full list of people. Undo covers every assignment change
- Existing tasks are unchanged: each keeps its current person, who becomes the lead
- Improved: a long list of assigned people now wraps onto a second line on the card instead of being cut off

## 0.102.0 — 2026-09-20
- Timeline: the window now remembers whether you left it in Day view or Week view
- The navy behind the button column and the header is now lighter in light mode and deeper in dark mode
- New safety check: the task file now records which version of the app has used it. If an older copy of the app opens a task file that a newer copy has been using (a second PC that hasn't been updated, say), it warns you before anything can be changed, and offers to close. It only warns when the newer version really does store something the older one doesn't know about

## 0.101.0 — 2026-09-20
- Timeline: the window now opens at the size you last left it, including full screen
- PDF reports no longer depend on a Windows font. If the usual one (Segoe UI) can't be read on a PC, the report is made in Lato, a free font now carried inside the app, instead of failing. Nothing changes on a PC where reports already worked
- About now credits the Lato font

## 0.100.1 — 2026-09-19
- The Template list now always shows at the top of a new task. With no templates yet, it says how to make one, and its Manage button is always there
- Right-click the New Task button to start a task straight from a template, or to open Manage Templates
- New shortcut: Alt+M opens Manage Templates from the main screen
- Timeline: hovering over a task now shows its due time, if it has one, and what it is waiting on

## 0.100.0 — 2026-09-19
- New: Quick Add from any program. While the app is running, press Ctrl+Alt+N anywhere to open a small New Task box, type the task and press Enter. The box stays open for more; Esc closes it
- Quick Add codes, each as its own word: !high !medium !low for priority, @sam for who, and /today /tomorrow /fri /+3 /10-15 for the due date. The line under the box shows how it was understood
- Quick Add remembers the project you used last. It can be switched off in Settings, which also tells you if another program already uses the key
- New: task templates. Fill in a task and click Save as Template (or right-click a task on the board), then pick it from the Template list at the top of a new task
- Templates keep the project, priority, who, goal, flags, sub-tasks, notes, website and recurring settings. Dates are kept as so many days from today
- Manage, beside the Template list, renames and deletes templates
- The board confirms a Quick Add with a short note, and Undo takes it back

## 0.99.0 — 2026-09-19
- New: Waiting On. When a task is held up, say who or what by (for example "Sam's quote") in the new Waiting On box on the task screen
- The card shows it in a highlighted line. Click the line to change it, or save it empty to clear it
- New Waiting On button beside No Due Date: shows every task that is waiting, across all columns, with a count
- Right-click a task, or a selection of tasks, and choose Waiting On to set or clear it without opening the task
- Moving a task into the Waiting column asks what it is waiting on (once, and only if it doesn't already say)
- Finishing a task clears what it was waiting on
- The Keyword filter searches it, and it is included in Copy as Text, task emails, reports, and Excel import and export. The import template has a new Waiting On column at the end; Waiting For or Blocked By work as headings too
- Undo covers it

## 0.98.1 — 2026-09-19
- Timeline: a task's box now sits at its start date, on the left, with the arrow running right to its due date. A task that started before the dates showing gets a dashed box in the first column
- The Today, Tomorrow and Within a Week buttons also show tasks that start on those days, even if they aren't due for a while. Tomorrow and Within a Week show them even while Hide Future is on
- Task screen: Start and Due are together on one line, with Recurring and the alert Time on the line below, all inside one box

## 0.98.0 — 2026-09-19
- Timeline: a task with a start date now has an arrow running along its row from the start date to its box at the due date, so you can see how long each task has and what overlaps. A dot marks the start
- A task that started before the dates showing has its arrow come in from the left edge
- A task due after the dates showing is drawn as a dashed box where it starts, says when it is due, and its arrow runs off the right-hand side
- Tasks that overlap are stacked on separate lines within their project so arrows never cross a box
- A task with a start date but no due date now appears on the Timeline, at its start date
- The printed Timeline shows the same arrows
- Works in week view and day view, and in the light and dark themes

## 0.97.0 — 2026-09-19
- New: a Start date on tasks, for work that can't begin until a certain day. It sits beside the due time on the task screen and is optional
- While the start date is still ahead, the card says when it starts
- New Hide Future button (beside Undo): keeps tasks off the board until their start date arrives, so you only see what you can work on now. While it is on, the button is outlined and shows how many tasks are hidden
- Hide Future is remembered between sessions, and Clear Filters leaves it alone. Finished tasks are never hidden by it
- The start date can't be after the due date: the task screen says so, and moving a due date earlier on the card pulls the start date back with it
- Recurring tasks keep the same gap between start and due on each new occurrence
- The start date is included in Copy as Text, task emails, reports, the Timeline (shown as "Oct 3 to Oct 20"), and Excel import and export. The import template has a new Start Date column at the end, and your own spreadsheet can head it Start or Not Before
- Undo covers the start date too

## 0.96.0 — 2026-09-19
- New: Undo. Press Ctrl+Z, or click the new Undo button beside New Task, to take back the last thing you did to a task
- It covers adding, editing, moving, dragging into a new order, duplicating, deleting, Archive Done, importing, and the quick changes on a card. A change to several selected tasks is undone in one go
- Hover over the Undo button to see what it will take back. A short note at the foot of the board confirms what was undone
- Undoing the completion of a recurring task also removes the next occurrence it created, and attachment files move back with the task
- The last 30 actions are remembered until you close the app. There is no redo
- Not covered: the Project, Goal, Flag and Who lists, Settings, adding or removing attachments, and the View Archived and View Deleted screens
- The delete prompts now say you can take a delete back with Undo

## 0.95.0 — 2026-09-19
- Right-click works on a whole selection: pick several tasks (Ctrl+click or Shift+click), right-click any of them, and the menu acts on all of them at once: Move All To, Priority, Assign To, Project, Add Flag, Duplicate All, and Delete
- Copy All as Text copies every selected task in full, and Copy Titles copies just the titles, one per line
- Deleting several tasks at once always asks first. If any of them repeat, it asks once whether to keep their series going
- A tick in the menu means every selected task already has that value
- Right-clicking a task outside the selection clears the selection and opens the usual one-task menu
- The one-task right-click menu also has Project now

## 0.94.0 — 2026-09-19
- Softer colours on the left-hand panel: the buttons and filter labels are toned down to be easier on the eyes, and the navy background (also behind the top banner) is a little lighter

## 0.93.0 — 2026-09-19
- Settings has a Cancel button: it puts every setting back to how it was when you opened Settings (Esc and the X do the same), and asks first if you changed anything. Save & Close keeps your changes
- Importing from Excel now works with your own spreadsheets: the headings can be on any row and in any column, and the task column can be headed Title, Task, or Task Details. Before, nothing imported unless the first column was headed Title
- Click the coloured Project, Who, Goal, or Flag label beside its filter to open that Manage screen
- The square buttons on the main screen have slightly rounded corners, matching the Goal, Flag and Keyword labels

## 0.92.0 — 2026-09-17
- Resize the filter lists: drag the small bar under the Project list, or under Priority and Who, to make them taller or shorter. Priority and Who resize together
- Double-click a bar to put its list back to the standard height. The app remembers the heights you choose

## 0.91.0 — 2026-09-17
- New Report a Problem button in Help and About: it opens an email to support with the app's error log attached, so you can tell us what went wrong. Nothing is sent until you click Send
- When the app hits an unexpected error, it now offers to open that problem report for you
- For your safety, a task's Website field now accepts only web links and email addresses. Links to files, folders or programs are refused, including in task files shared by someone else
- An email address in the Website field now opens a new email
- The Project filter list is now the same height as Priority and Who, and the Goal and Flag filters match the Keyword box

## 0.90.0 — 2026-09-17
- Move several tasks at once: Ctrl+click (or Shift+click for a range) to pick them, then drag any one of them to another column, or to a new spot in their own column
- Selected tasks are highlighted, the number picked shows at the top of the board, and Esc clears the selection
- The Project filter list is twice as tall, and Priority and Who now sit side by side, each twice as tall as before, so you can see more of each without scrolling

## 0.89.0 — 2026-09-17
- Much faster on big boards: the board now only draws the tasks you can see, so with thousands of tasks it opens in under a second instead of 20+ seconds and uses a fraction of the memory
- Filtering, sorting and resizing the window stay quick however many tasks you have
- Fixed a long one-time freeze on big boards the first time another window (such as the Timeline) was opened
- Dragging tasks to reorder them works as before, including while a filter is on

## 0.88.1 — 2026-09-17
- The Archived Tasks list, and reports that include archived tasks, open in a fraction of a second on large boards — with 6,000 archived tasks they previously took about 16 seconds

## 0.88.0 — 2026-09-16
- Right-click a task on the board for a menu of everything you can do with it: Edit, Copy as Text, Copy Title, Duplicate, Move To, Priority, Assign To, Add Flag, Open Website, Email Task, and Delete
- Copy as Text puts the whole task on the clipboard — status, project, priority, due date, who it's assigned to, goal, flags, notes, and sub-tasks — ready to paste anywhere
- Duplicate makes a copy of a task in the same column with all its details and its sub-tasks unticked (attached files aren't copied)

## 0.87.0 — 2026-09-16
- The Edit Task dialog now shows when the task was completed and when it was last updated, beside the ? button at the bottom
- The Help screen has a What's New button, next to About, for seeing what changed in recent updates

## 0.86.0 — 2026-09-15
- Tasks now record when they were completed. Cards in Done show "Completed" with the date and time instead of "Updated", and editing a finished task no longer changes it
- The Archived list shows when each task was completed as well as when it was archived
- Report Builder shows the completion date on finished tasks and can sort by Completed Date
- Tasks you'd already finished get their completion time filled in from their history

## 0.85.0 — 2026-09-15
- Task Due Now alerts have a Snooze button: be reminded again in 15 minutes, 1 hour, 2 hours, 4 hours, or 1 day
- Fixed the Close button (and Esc) doing nothing on a Task Due Now alert

## 0.84.1 — 2026-09-14
- The Imported Tasks review window now wraps long task descriptions instead of stretching past the edge of the screen, so the Imported checkboxes are always visible
- Fixed Save Changes in Imported Tasks clearing each task's due time, website link, and "force edit upon completion" setting
- Fixed editing a task from the Timeline clearing its due time

## 0.84.0 — 2026-09-14
- Email This Task now works without classic Outlook. With the new Outlook, another email app, or no Outlook at all, the email opens in your default email app, and a folder with the task's Excel file and attachments opens beside it so you can drag them in
- Task emails now include the due time, not just the date
- Help has new topics for emailing tasks, keeping separate task files, and backups, and now covers Timeline's Day view, colours and printing, and Report Builder's saved views, sorting and page orientation

## 0.83.2 — 2026-09-14
- AM and PM buttons beside the due Time. The highlighted one shows how the time will be saved; click to switch
- A time typed without AM or PM (e.g. 2:30) now follows the button you clicked, or if you haven't clicked one, is read as a working hour (7 to 11 AM, 12 to 6 PM) instead of always being AM
- The Time box also accepts 2:30p, 7a, and p.m.

## 0.83.1 — 2026-09-14
- The Time field in Add/Edit Task now shows a grey "e.g. 2:30 PM" hint while it's empty, like the date picker's "Select a date"

## 0.83.0 — 2026-09-13
- Tasks can now have an optional due Time alongside the Due Date (typed like 2:30 PM, 2pm, or 14:30), shown on the card
- While the app is running, a Task Due Now alert pops up with a sound when a task's due time arrives, even if the board is minimised. Check the task off to mark it Done, or double-click to open it
- Each task alerts once for its time; moving the time later makes it alert again. Recurring tasks carry their time forward
- New Settings option to turn the due-time alerts off

## 0.82.1 — 2026-09-13
- Rebalanced Settings: moved Backups to the left column (alongside Behavior) so both columns run about the same length instead of the right column towering over the left
- Fixed Help buttons to scroll their topic to the top of the Help screen instead of just barely into view at the bottom

## 0.82.0 — 2026-09-13
- Timeline task boxes are now colour-coded by priority (High/Medium/Normal/Low), both on screen and when printed, using the same colours as the priority badge on the board
- Add/Edit Task, Report Builder, Timeline, and Settings each now have a Help (?) button that opens Help scrolled straight to that topic

## 0.81.0 — 2026-09-13
- The "delete a recurring task" prompt now shows plain, clearly labeled buttons (Delete This Occurrence, Keep Series Going / Delete This Occurrence, End Series / Cancel) instead of a generic Yes/No/Cancel dialog whose meaning wasn't obvious
- Settings now has an About button at the bottom, next to Save & Close
- Fixed a stray blue drag-and-drop insertion line sometimes staying visible on the board after finishing a drag

## 0.80.0 — 2026-09-09
- The app now automatically backs up your task file each time it closes, keeping the most recent 20 by default. New Settings > Backups section: turn it off, change how many to keep, back up on demand, or open the backups folder directly

## 0.79.0 — 2026-09-09
- Settings > Data Storage can now open or switch to a different task file entirely - like separate company files in accounting software, each is a fully independent board with its own tasks, columns, and settings. Open Existing File... or New File... to pick one, or quick-switch from a remembered list of recent files. Switching restarts the app; nothing about the file you're leaving is touched or deleted

## 0.78.0 — 2026-09-09
- New Semi-Monthly recurring option, for tasks that repeat twice a month. It holds two fixed dates rather than repeating every 15 days, so it doesn't drift through the calendar the way Bi-Weekly does: a task due on the 3rd repeats on the 3rd and the 18th, one due on the 20th repeats on the 5th and the 20th
- Due dates from the 13th to the 15th and from the 28th to the 31st settle onto the 15th and the last day of the month — the conventional twice-monthly pairing, and the only one that holds its dates through February. Dates from the 1st to the 12th keep their own pair permanently

## 0.77.0 — 2026-09-08
- Email This Task now also attaches a one-row Excel file with the task's fields, so a recipient who runs Kanban Task Board can pull it straight into their own board via Import Tasks instead of retyping it

## 0.76.1 — 2026-09-07
- The Today / Tomorrow / Within a Week / No Due Date buttons are no longer cumulative: each now clears every other filter first — including a saved Alt+0-9 filter that was applied — so you always get that due date across the whole board rather than within whatever was already narrowed down. Alt+T already worked this way and is unchanged

## 0.76.0 — 2026-09-05
- Pressing Escape (or Cancel, or the window's X) after entering or changing anything in the Add/Edit Task dialog now asks to confirm before discarding it, instead of closing silently. Closing an untouched dialog, or one you've just saved, still closes straight away
- The same confirmation now guards the imported-tasks review grid, where Close previously discarded any edits made since the last Save Changes, and the small "add a new project/goal/flag/person" name prompt

## 0.75.0 — 2026-09-04
- Task Details/Notes spell check now accepts both Canadian and American spellings (colour/color, centre/center, travelled/traveled, etc.) instead of flagging one dialect as misspelled

## 0.74.0 — 2026-09-04
- Task Details/Notes spell check now uses Canadian English (was US English)
- Timeline print now draws light vertical lines dividing the date/week columns

## 0.73.0 — 2026-09-03
- Email This Task now signs off with Outlook's own default signature when one is configured (captured by displaying the compose window before setting the body, then splicing our content in ahead of it), falling back to a simple signature built from new Name/Title/Email/Phone fields under Settings > Your Details when Outlook has none. Any of the four fields can be left blank

## 0.72.0 — 2026-09-03
- Add saved report views to Report Builder: name and save the full set of fields (columns, filters, sort/group, scope, orientation, Notes/Sub-tasks toggles) and reload it later from a dropdown next to Load/Save View/Delete View
- Report Builder: the Done column is now unchecked by default when opening the window
- Report Builder: the Parameters summary moves into the header band, right-aligned and level with "Generated...", in a larger font, instead of a separate line below it
- Hover the sidebar's Custom Filters button to preview every saved Alt+0-9 slot (name and summary) without opening the manage dialog

## 0.71.5 — 2026-09-02
- Internal review and refactor, no functional change: saving a task's flags, sub-tasks, and attachments now writes each set in a single transaction with one reused statement instead of committing every row separately, which was the main cost of saving a task
- Filtering the board no longer rebuilds the selected Project/Priority/Who lists once per card, so typing in the Keyword box no longer allocates thousands of throwaway lists per keystroke
- Editing a card no longer rewrites the sort order of every card on the board when nothing actually moved
- Removed the repeated twelve-argument save call and the repeated post-change refresh from every card operation, so a newly added field can no longer be missed on one path

## 0.71.4 — 2026-09-02
- Give the From/To due-date range the same colour-filled label boxes as the rest of the filters, moving their labels off their own line and reclaiming another row
- Colour the Clear Filters (orange) and Custom Filters (indigo) buttons instead of leaving them plain grey

## 0.71.3 — 2026-09-02
- Tighten the sidebar's filter block: each filter's label now sits in a colour-filled box beside its control instead of on its own line above it, reclaiming six rows of vertical space. Project, Priority, and Who are rotated into a narrow spine alongside their lists; Goal, Flag, and Keyword stay horizontal

## 0.71.2 — 2026-09-02
- Widen the sidebar buttons (66px to 72px, sidebar 344px) so Manage Projects and Reminders stop looking squished
- Remove the "Sort & Add", "Filter", and "Due" section labels from the sidebar — self-evident from the buttons themselves — and tighten the spacing now that they're gone
- Drop the "(Ctrl/Shift-click for multiple)" wording from the board's Project/Priority/Who filter labels and tooltips
- Move the version number and copyright line from the bottom of the sidebar to the top-right of the header, under the Test Build badge

## 0.71.1 — 2026-09-02
- Move the Due quick-filter buttons and date range to the top of the sidebar Filter section, above Project
- Move Settings and Help into the same row as Close, and Reminders and dark/light mode toggle into the same row as Report Builder and Timeline
- Shrink Clear Filters and Custom Filters to half width, side by side, instead of stacked full-width

## 0.71.0 — 2026-09-02
- Align the four Manage buttons (Projects/Goals/Flags/Who) into a single row
- Add printing to the Timeline: a Print button opens the same preview/print window Report Builder uses, rendering the currently visible range and zoom level as a paginated landscape document
- Project, Priority, and Who filters — on both the board and Report Builder — are now multi-select: Ctrl-click or Shift-click to pick more than one, matching any of the selected values. Saved Alt+0-9 custom filter slots and the remembered last-session filters upgrade automatically; older single-value slots keep working

## 0.70.3 — 2026-09-02
- Widen the sidebar button panel (280px to 320px) so the Settings/Help/Report Builder/Timeline row fits its fourth button without overflowing
- Timeline: freeze the date-header row so it stays visible while scrolling through project rows, and add alternating row shading to make each project's row easier to track across the columns

## 0.70.2 — 2026-09-02
- Timeline: double-click a task block to open it in the same task dialog the board uses, with any change saved and the Timeline refreshed on close

## 0.70.1 — 2026-09-02
- Timeline: add a Day view alongside the default Week view — zoom in to see 21 daily columns (each labelled with weekday and date) instead of 12 weekly ones, then zoom back out. Prev/Next paging adjusts to match (1 week at a time in Day view, 4 weeks in Week view)

## 0.70.0 — 2026-09-02
- Add a Timeline view (Alt+L): projects down the left, weekly date columns across the top, and each task with a due date shown as a block in the week it falls due, labelled with its title, who it's assigned to, and its due date. Shows 12 weeks at a time with ◀ 4 Weeks / Today / 4 Weeks ▶ navigation; Done tasks are left out unless you check Include Done tasks

## 0.69.3 — 2026-09-02
- Report Builder: print and preview now show a "Parameters" line under the header summarizing every filter, due-date range, custom filter, sort order, group-by, and scope choice the report was built with, so a saved or printed report is self-describing

## 0.69.2 — 2026-09-02
- Report Builder: add a Portrait/Landscape page orientation option for the PDF export and preview

## 0.69.1 — 2026-09-02
- Report Builder: sort the Category level (and Group By) by the board's own column order (To Do, In Progress, On Hold, Waiting, Done) instead of alphabetically; archived rows always sort last
- Report Builder: add Today and Clear buttons beside the due-date range fields, and Clear buttons beside the archived date range fields
- Report Builder: add a "Reset all fields" button that restores every filter, date range, checkbox, and sort/group selection to its opening default

## 0.69.0 — 2026-09-02
- Report Builder: add a due-date range filter (From/To) with a checkbox to also include tasks that have no due date at all
- Report Builder: add a Custom Filters section listing your saved Alt+0-9 filter slots as checkboxes — check one or more and the report includes any task matching at least one of them, in place of the filters above
- Report Builder: add three Sort Order levels (1st/2nd/3rd — Category, Priority, Who, Due Date, Project, Goal) to control row order within each group; an option already used as Group By or an earlier sort level is grayed out to prevent picking it twice

## 0.68.0 — 2026-09-01
- Add a What's New screen that appears the first time you open a newly updated version, listing everything added across the last five updates. It can be turned off in Settings, where a Show What's New button also brings it up any time
- Add ten custom filter slots on Alt+0 to Alt+9. Set the board's filters how you like, then save the whole combination — project, priority, who, goal, flag, due date or range, and keyword — to a slot under a name of your choosing, and recall it with one keystroke. A Custom Filters button beside Clear Filters manages the slots

## 0.67.3 — 2026-09-01
- Darken the category, who, and project lettering on each row of the startup Task Reminders window, which was washed out against the light background
- Add spell checking to the sub-task fields, matching the Task and Notes fields

## 0.67.2 — 2026-09-01
- Add an Alt+T shortcut that shows just what's due today (and anything overdue), clearing every other filter first so it's the whole board's today, not today within whatever was already narrowed down

## 0.67.1 — 2026-09-01
- Extend calendar mouse-wheel month navigation to every remaining date picker: the board's due-date range filter, the Archived and Deleted lists' date ranges, Report Builder's archived date range, and the imported-tasks review grid's per-row due date

## 0.67.0 — 2026-09-01
- Add spell checking (red squiggly underlines, right-click suggestions) to the Task and Notes fields in the Add/Edit Task dialog

## 0.66.1 — 2026-09-01
- Fix calendar mouse-wheel scrolling, which didn't actually work in the previous version: the theme gives a date picker's internal calendar its own style, so the app-wide style meant to carry the handler never applied to it

## 0.66.0 — 2026-09-01
- Scroll the mouse wheel over an open calendar to move a month at a time (up for earlier, down for later)
- Remove the four screenshots from the Help screen
- Widen the gap between the Recurring task checkbox and its pattern dropdown, and give the dropdown a minimum width so the longer options aren't cramped

## 0.65.2 — 2026-08-30
- Darken each dialog's bottom-right copyright line, which was faded to near-invisible against a light background

## 0.65.1 — 2026-08-30
- Show a subtle copyright line in the bottom-right corner of every dialog. The main board, splash screen, and About dialog are left alone, since each already displays it as part of its own design

## 0.65.0 — 2026-08-30
- Replace the Help screen's About section with a proper About dialog, opened by a new About button beside Close: app identity and icon, version, company and copyright, what the app does, this installation's channel/database/settings paths and runtime, acknowledgements, plus Copy details and a Website button linking to hillierconsulting.ca
- Add an optional Website field to each task in the Add/Edit Task dialog, with an Open button that launches the link in your default browser (a link typed without http:// still works); the link is remembered with the task and carried onto a recurring task's next occurrence
- Cards can now be dragged up and down within their column at any time — no mode to switch on first. Doing so hand-arranges that column and unhighlights every sort button; clicking any sort button takes over again. The Manual Sort button added in 0.64.0 is gone, since dragging now does its job on its own

## 0.64.0 — 2026-08-30
- Add manual card sorting: a new Manual Sort button turns off auto-sorting so cards can be dragged up/down within a column into any order, which is then remembered; clicking any other sort button (Project/Due Date/Who/Priority) overrides Manual Sort and turns it back off

## 0.63.9 — 2026-08-30
- Add an About section to the Help screen: app name, version, copyright, and an editable Website field with an Open button that launches it in your default browser

## 0.63.8 — 2026-08-30
- Add/Edit Task dialog: the Recurring task checkbox now sits centered on the same row as the Due Date input instead of floating up near the labels above it, and Force edit upon completion moved from spanning the full row to sitting directly under the Goal dropdown

## 0.63.7 — 2026-08-30
- Fix Report Builder text overlapping: a Title or Notes with an embedded line break (both fields allow multi-line input) was rendering as one TextBlock spanning two physical lines in a space budgeted for one, overlapping whatever came after it — each line is now measured and placed on its own
- Wrap long sub-task titles in the report, which previously ran off the page edge unwrapped like the row Title used to

## 0.63.6 — 2026-08-30
- Dim and disable a card's quick-move button for the column it's already in, since clicking it there was a no-op

## 0.63.5 — 2026-08-30
- Rework the Add/Edit Task dialog's field layout: Priority, Category, and Who now sit on one row, and Due Date, Recurring, and Goal are grouped together on the next row

## 0.63.4 — 2026-08-30
- Fix Report Builder: a long task title now wraps across multiple lines instead of running off the edge of the page/preview, matching how the meta line and notes already wrapped

## 0.63.3 — 2026-08-28
- Rename "Task details" to "Task" in the Add/Edit Task dialog, and cap it at 255 characters

## 0.63.2 — 2026-08-28
- Fix a flickering sub-task drag indicator: DragLeave was firing spuriously whenever the mouse crossed over a row's textbox/checkbox/delete button, toggling the drop-position line hidden and shown as it tracked across the row

## 0.63.1 — 2026-08-28
- Show an insertion-line indicator at the exact spot a dragged sub-task would land, tracking the mouse as you drag it to reorder

## 0.63.0 — 2026-08-28
- Let deleting a recurring task optionally keep the series going: the board's delete button now offers a three-way choice for eligible recurring cards — delete and spawn the next occurrence, delete and end the series, or cancel — instead of always ending it

## 0.62.0 — 2026-08-28
- Add sub-task drag-reordering via a drag handle on each row; checking a sub-task off now also auto-sorts completed sub-tasks to the bottom
- Expand the Notes box from 50px to 110px tall

## 0.61.2 — 2026-08-26
- Fix the Add/Edit Task dialog's Cancel/Add Task buttons becoming unreachable with a long sub-task list: the scrollable form area now has its own height cap, so it gets its own scrollbar instead of just growing the whole window past the screen's bottom edge
- Tighten sub-task row spacing (less padding per row, smaller remove button) so more fit on screen at once

## 0.61.1 — 2026-08-25
- The Edit Task dialog's Email button now reacts live to the Who selection instead of only reflecting the card's already-saved assignee — picking someone with an email on file shows the button immediately, no save/reopen needed

## 0.61.0 — 2026-08-25
- Add emailing a task card via Outlook: people can now have an email address on file (Manage Who), and any card assigned to someone with one gets an Email quick-action — both directly on the card and in the Add/Edit Task dialog — that opens a pre-filled Outlook compose window for review before sending

## 0.60.0 — 2026-08-24
- Fix Help screen text wrapping: a bullet's second line now aligns under the first word of its text instead of under the bullet character
- Add four screenshots to the Help screen (main board, Add/Edit Task dialog, Report Builder, Dashboard) so key screens can be seen at a glance alongside their descriptions
- Add MSIX packaging for Microsoft Store submission (build tooling only — not yet installed/run in packaged form, since Store submission still needs a signing cert or dev-mode sideload)
- Add a README.md documenting the repo's folder structure, for browsing on GitHub or locally

## 0.59.5 — 2026-08-22
- Help screen accuracy pass (audited the whole thing against the current code, no behavior changes): documented the Archived/Deleted lists' Clear Dates button; fixed the Excel import template's required column — it's labeled "Title", not "Task Details" (the review grid afterward does say "Task Details", which was already correct); corrected the Dashboard's chart list to the actual four charts (Status Distribution and Priority Mix are one combined chart, not two) and noted its extra "In Done" summary tile

## 0.59.4 — 2026-08-22
- Internal refactor, no functional change: consolidated the four near-identical ContextMenu-building blocks in MainWindow.xaml.cs (the card's Flags/Priority/Who/Project quick-edit popups) into one shared generic helper

## 0.59.3 — 2026-08-22
- Internal refactor, no functional change: split the 1149-line DatabaseService.cs into 11 focused partial-class files by entity (Schema, Settings, Columns, Cards, SubTasks, Attachments, Flags, Projects, People, Goals), same treatment as MainViewModel.cs in the last update

## 0.59.2 — 2026-08-22
- Internal refactor, no functional change: split the 1339-line MainViewModel.cs into 11 focused partial-class files by concern (Settings, Dashboard, Sorting, Filters, Cards, Attachments, Recurring, ArchiveDelete, ManagedLists, Import) for easier navigation and maintenance going forward

## 0.59.1 — 2026-08-22
- Add a Clear Dates button next to the Archived and Deleted task lists' From/To date range, to reset the filter back to showing everything

## 0.59.0 — 2026-08-22
- Add permanent delete to the Archived and Deleted task lists: right-click a task for Permanently Delete, with a confirmation prompt — this actually erases it (and any attachments still stored with it), unlike the regular Delete on the board
- Add a From/To date range filter to both the Archived and Deleted task lists, filtering by when each task was archived or deleted

## 0.58.1 — 2026-08-22
- Extend the previous fix to existing data: recurring tasks that were already completed (in Done or Archived) before that update are now retroactively marked as having already spawned their next occurrence, so reactivating one of them and marking it Done again won't spawn a duplicate either — closes the gap where only completions from that point forward were protected

## 0.58.0 — 2026-08-22
- Fix a duplicate-task bug: a recurring task that's completed, archived, then reactivated and marked Done again no longer spawns a second copy of its next occurrence — each task now only ever spawns its successor once

## 0.57.1 — 2026-08-22
- Fix dialogs/lists jumping slightly when hovering a button, text field, date picker, dropdown, or card: hover now only changes the border's color, never its thickness (the thicker border's space is reserved permanently instead), so nothing around it shifts

## 0.57.0 — 2026-08-22
- '+ File...' now also copies the chosen file into the task's Attachments folder (instead of linking to its original location), matching drag-and-drop — so it moves with the task into Done/Archived/Deleted and is unaffected by later changes to the original file
- Renamed the "Linked Files Default Path" setting to "Attach File Default Path" and rewrote its Settings/Help wording to describe copying, replacing a stale note left over from before file attachments were fully built out

## 0.56.0 — 2026-08-22
- Dragging a file onto the attachments area (or directly onto a card) now copies it into the Attachments folder right away, instead of just linking to its original location — so it's fully owned by the task from the start and actually moves into Done/Archived/Deleted when the task's status changes, matching what already happens for pasted screenshots

## 0.55.1 — 2026-08-22
- Fix buttons app-wide (including every button in the Add/Edit Task dialog) so hover actually highlights with a visible accent-colored border, not just a barely-noticeable opacity dim

## 0.55.0 — 2026-08-19
- Date pickers now highlight on hover too (the sidebar's From/To range and the Add/Edit Task dialog's Due Date), via a central template fix that covers every DatePicker in the app
- Added a reusable hover style for text fields and applied it to the Add/Edit Task dialog's Task Details, Notes, and sub-task title fields, alongside the sidebar's Keyword box from the last release
- Confirmed every button and dropdown in the Add/Edit Task dialog already had hover feedback from prior fixes — no gaps found there

## 0.54.0 — 2026-08-19
- Keyword search now also matches task Notes, not just title/project/who
- Filter dropdowns and the Keyword box now highlight on hover too, matching the button/card treatment from the last release

## 0.53.0 — 2026-08-19
- Buttons and cards now highlight on mouse hover, app-wide (several button styles had no hover feedback at all)
- Attachments (both linked files and pasted screenshots) now auto-organize into Done/Archived/Deleted subfolders of the Attachments folder as a task's status changes, and move back if it returns to the board; a file still shared with another task is left in place

## 0.52.0 — 2026-08-19
- Esc now clears every filter on the main board, from any focus state (previously nothing was wired up, so some controls' own native Escape handling made it look like it only cleared some filters)
- Add Alt+H shortcut to open Help

## 0.51.5 — 2026-08-19
- Fix due-date popup freeze for real: release stuck mouse capture

## 0.51.4 — 2026-08-19
- Fix due-date popup freeze when picking a date from the calendar

## 0.51.3 — 2026-08-19
- Widen the sidebar and drop the "Other" section header

## 0.51.2 — 2026-08-19
- Stability pass: close every remaining instance of the popup-close/collection-mutation deadlock

## 0.51.1 — 2026-08-19
- Fix remaining board freeze: due-date popup closing synchronously

## 0.51.0 — 2026-08-19
- Fix board freeze; sort reminders by due date then priority; add due-date range filter; dialog wording ("Save & Close")

## 0.50.1 — 2026-08-18
- Brighten card Project name; include overdue tasks in the "Within a Week" filter

## 0.50.0 — 2026-08-18
- Support multi-key sorting on the board with Ctrl+click

## 0.49.0 — 2026-08-18
- Let a card's Project be changed directly from the board

## 0.48.2 — 2026-08-18
- Hide the quick-add-flag button on compact cards

## 0.48.1 — 2026-08-18
- Fix Outlook drag-drop attachments: DV_E_FORMATETC on classic Outlook

## 0.48.0 — 2026-08-18
- Add drag-and-drop attachments from Outlook and Explorer

## 0.47.3 — 2026-08-18
- Fix quick-action button padding and align colors to column status

## 0.47.2 — 2026-08-18
- Formatting polish: quick buttons, Close button, footer, Tomorrow wrap, gaps

## 0.47.1 — 2026-08-18
- Dedup the four managed-list CRUD blocks (Project/Person/Goal/Flag)

## 0.47.0 — 2026-08-18
- Add Who/Priority/Category to reminder dialog; round buttons app-wide

## 0.46.1 — 2026-08-18
- Fix filters not applying at startup; add crash resilience and logging

## 0.46.0 — 2026-08-18
- Live-refresh reminder rows, two-column Add Task layout, Today date shortcuts

## 0.45.1 — 2026-08-18
- Fix dark-mode contrast for ComboBox and DatePicker chrome app-wide

## 0.45.0 — 2026-08-18
- Report Builder: archived-only scope + date range + sub-task completion counts; reflow Settings; fix dark-mode selected dropdown item

## 0.44.0 — 2026-08-17
- Rename columns, remember last view, archived tasks + counts in reports, dark-mode dropdown fix

## 0.43.0 — 2026-08-17
- Add mark-done checkbox to reminders, Alt+R shortcut, keep list open on double-click

## 0.42.0 — 2026-08-17
- Add due-date reminder pop-up on startup, plus a manual Reminders button

## 0.41.1 — 2026-08-17
- Alternate row banding for Archived Tasks, tighter row spacing, Enter-to-submit on several dialogs

## 0.41.0 — 2026-08-17
- Fix washed-out dashboard chart colors, add stacked charts

## 0.40.0 — 2026-08-17
- Add per-card "Force edit upon completion" toggle

## 0.39.2 — 2026-08-17
- Make dark-mode column header text pure white

## 0.39.1 — 2026-08-17
- Darken column colors in dark mode, add shortcut hints to tooltips

## 0.39.0 — 2026-08-17
- Add Alt+ keyboard shortcuts and Esc-to-close on dialogs

## 0.38.0 — 2026-08-17
- UI polish: tighter Manage rows, readable confirmations, Low priority

## 0.37.2 — 2026-08-17
- Fix the actual cause of the whole-app freeze on quick-edit

## 0.37.1 — 2026-08-17
- Fix the real cause of the quick-edit freeze

## 0.37.0 — 2026-08-17
- Fix quick-edit freeze; add due date quick-edit on cards

## 0.36.0 — 2026-08-17
- Reposition flag button, add inline priority/assignee edit on cards

## 0.35.0 — 2026-08-17
- Add Confirm Archive setting; report preview is now a real print preview

## 0.34.0 — 2026-08-17
- Focus Project on task dialog, add recurrence options, highlight active sort

## 0.33.0 — 2026-08-16
- Make task column width configurable in Settings

## 0.32.1 — 2026-08-16
- Widen task columns by 20%

## 0.32.0 — 2026-08-16
- Reorder task dialog, add flag quick-add, alphabetical sorting, and polish

## 0.31.0 — 2026-08-16
- Add keyboard shortcuts for new task, report builder, and quit

## 0.30.0 — 2026-08-16
- Highlight overdue tasks, require Project field, add Unassigned filters

## 0.29.2 — 2026-08-16
- Fix Close button center alignment

## 0.29.1 — 2026-08-16
- Sidebar layout fixes

## 0.29.0 — 2026-08-16
- Convert Who to a managed list; improve card layout

## 0.28.0 — 2026-08-16
- Add Windows installer with Production/Test channel separation

## 0.27.0 — 2026-08-16
- Add task attachments: linked files and pasted screenshots

## 0.26.0 — 2026-08-16
- Auto-clean up old database file after changing storage location

## 0.25.0 — 2026-08-16
- Add Active/Inactive toggle for Projects, Goals, and Flags

## 0.24.0 — 2026-08-16
- Add By Project and By Who charts to Dashboard

## 0.23.0 — 2026-08-16
- Add Dashboard: header stats strip + hand-rolled chart window

## 0.22.2 — 2026-08-16
- Remove Due filter dropdown, keep quick-select buttons only

## 0.22.1 — 2026-08-16
- Include overdue tasks in the "Today" due filter

## 0.22.0 — 2026-08-16
- Add Sort by Priority, Due quick-filters, rename Compact Cards, reactivate on double-click

## 0.21.0 — 2026-08-16
- Use Default Import Path for template save; add Linked Files Default Path

## 0.20.1 — 2026-08-16
- Suppress Excel alert on new Project/Goal values; left-align Due Date column

## 0.20.0 — 2026-08-16
- Allow new Project/Goal on Excel template; enter dates MM/DD/YYYY, show DD-MMM-YYYY

## 0.19.2 — 2026-08-16
- Fix Excel template dropdown validation shifted one column left

## 0.19.1 — 2026-08-16
- Constrain Excel template fields to dropdowns; widen imported-tasks columns

## 0.19.0 — 2026-08-16
- Add Excel task import, imported-task review, and slightly darker background

## 0.18.0 — 2026-08-15
- Remember window size and position between sessions

## 0.17.0 — 2026-08-15
- Add double-click column header to create a task pre-assigned to that column

## 0.16.1 — 2026-08-15
- Fix: window no longer auto-expands when a column overflows

## 0.16.0 — 2026-08-15
- Add Report Builder: customizable report dialog, on-screen preview, and PDF export

## 0.15.0 — 2026-08-15
- Add full-screen/confirm-delete/note-on-complete settings; center sidebar buttons

## 0.14.0 — 2026-08-15
- Add default export/import paths in Settings and a Help dialog

## 0.13.0 — 2026-08-15
- Make Project/Goal clear non-destructive, add Notes field, tighten dialog

## 0.12.0 — 2026-08-15
- Tighten Task dialog layout, add inline delete for Project/Goal, add card size toggle

## 0.11.0 — 2026-08-15
- Add optional sub-task checklists to tasks

## 0.10.3 — 2026-08-15
- Give inline +New buttons more breathing room; rename Add Task to New Task

## 0.10.2 — 2026-08-15
- Restyle inline +New buttons as small, consistently-aligned "+" icons

## 0.10.1 — 2026-08-15
- Fix cropped prompt dialog buttons and put Sort & Add on one row

## 0.10.0 — 2026-08-15
- Polish task dialog, sidebar buttons, card styling, and splash logo

## 0.9.0 — 2026-08-15
- Add task flags, soft-delete with reactivation, and splash settings

## 0.8.0 — 2026-08-15
- Version bump (no functional change)

## 0.7.0 — 2026-08-15
- Add top banner, unified sidebar, Settings dialog, splash screen, and rework versioning (renumbered down from 1.2.0 — see note above)

## 1.2.0 — 2026-08-14
- Add quick-action buttons, last-updated timestamps, and dark mode

## 1.1.0 — 2026-08-14
- Add double-click-to-edit and Priority/Due Date/Who fields to tasks

## 1.0.0 — 2026-08-13
- Relayout controls, add archived-tasks viewer, card history log, and app versioning
