# DN-11 – Smart Campus Service Portal (Feature Extension)

ASP.NET Core 8 Minimal API + vanilla HTML/CSS/JS front end (served from `wwwroot`).

## Run
```bash
dotnet restore
dotnet run
```
Open http://localhost:5111 (or the URL printed in the console). Swagger UI: `/swagger`.
Requires the .NET 8 SDK.

## Base features (from the experiment)
Create / view / update / delete service requests, search + status/category filters, dashboard counters, validation.

## Extended features
| Feature | Where |
|---|---|
| JSON-file persistence (`App_Data/data.json`, seeded on first run) | `Services/DataStore.cs` |
| Status timeline (history of every status change) | `StatusHistory` model, detail modal |
| Conversation thread (student / staff comments) | `POST /api/requests/{id}/comments` |
| Student feedback: 1-5 star rating once Resolved | `POST /api/requests/{id}/feedback` |
| SLA due dates by priority (High 1d, Medium 3d, Low 7d) + overdue flag | `DataStore.DueFor`, `IsOverdue` |
| Staff assignment (`AssignedTo`) | `PUT /api/requests/{id}` |
| Priority filter, sorting, server-side pagination | `GET /api/requests?priority=&sort=&dir=&page=&pageSize=&overdue=` |
| CSV export (respects filters, formula-injection safe) | `GET /api/requests/export` |
| Insights: requests per category, resolution rate, avg resolution time, avg rating, overdue count | `GET /api/dashboard` |
| Announcements CRUD (Info / Warning / Urgent) | `GET/POST /api/announcements`, `DELETE /api/announcements/{id}` |
| Dark mode toggle, responsive layout, Esc to close dialogs | `wwwroot/` |

## API summary
| Method | Route | Purpose |
|---|---|---|
| GET | /api/health | health check |
| GET | /api/requests | paged, filtered, sorted list |
| GET | /api/requests/{id} | single request with comments + history |
| POST | /api/requests | create |
| PUT | /api/requests/{id} | staff update (status, priority, remark, assignee) |
| DELETE | /api/requests/{id} | delete |
| POST | /api/requests/{id}/comments | add comment |
| POST | /api/requests/{id}/feedback | rate resolved request |
| GET | /api/requests/export | CSV download |
| GET | /api/dashboard | statistics |
| GET/POST/DELETE | /api/announcements | announcements |

To reset demo data, stop the app and delete the `App_Data` folder.
