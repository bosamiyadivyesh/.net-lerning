const api = "/api";
const $ = (id) => document.getElementById(id);
const esc = (value) =>
  String(value ?? "").replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[c]);
const srId = (id) => `#SR-${String(id).padStart(4, "0")}`;
const fmtDate = (d) => new Date(d).toLocaleDateString("en-IN", { day: "2-digit", month: "short", year: "numeric" });
const fmtDateTime = (d) => new Date(d).toLocaleString("en-IN", { day: "2-digit", month: "short", hour: "2-digit", minute: "2-digit" });

const state = { page: 1, pageSize: 6, overdue: false, openId: null };

function toast(message) {
  const el = $("toast");
  el.textContent = message;
  el.classList.add("show");
  setTimeout(() => el.classList.remove("show"), 2800);
}

async function call(url, options) {
  const r = await fetch(url, options);
  if (r.status === 204) return { ok: true, data: null };
  let data = null;
  try { data = await r.json(); } catch { /* no body */ }
  return { ok: r.ok, data, status: r.status };
}
function errorText(res, fallback) {
  if (res.data?.message) return res.data.message;
  if (res.data?.errors) return Object.values(res.data.errors).flat()[0];
  return fallback;
}
const jsonOpts = (method, body) => ({ method, headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) });

/* ---------------- Theme ---------------- */
function applyTheme(t) {
  document.documentElement.setAttribute("data-theme", t);
  $("themeBtn").textContent = t === "dark" ? "☀" : "☾";
}
function toggleTheme() {
  const next = document.documentElement.getAttribute("data-theme") === "dark" ? "light" : "dark";
  try { localStorage.setItem("sc-theme", next); } catch { /* ignore */ }
  applyTheme(next);
}
(function initTheme() {
  let t = "light";
  try { t = localStorage.getItem("sc-theme") || (matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light"); } catch { /* ignore */ }
  applyTheme(t);
})();

/* ---------------- Dashboard ---------------- */
async function loadDashboard() {
  const { data: d } = await call(api + "/dashboard");
  if (!d) return;
  $("totalCount").textContent = d.total;
  $("submittedCount").textContent = d.submitted;
  $("progressCount").textContent = d.inProgress;
  $("resolvedCount").textContent = d.resolved;
  $("overdueCount").textContent = d.overdue;
  $("avgRating").textContent = d.avgRating ?? "–";
  $("ratingNote").textContent = d.ratingCount ? `From ${d.ratingCount} feedback response${d.ratingCount > 1 ? "s" : ""}` : "No feedback yet";
  $("ring").style.setProperty("--p", d.resolutionRate);
  $("ringText").textContent = d.resolutionRate + "%";
  $("avgHours").textContent = "Avg. resolution time: " + (d.avgResolutionHours != null ? d.avgResolutionHours + " h" : "–");
  const max = Math.max(1, ...d.byCategory.map((c) => c.count));
  $("categoryBars").innerHTML = d.byCategory
    .map((c) => `<div class="bar-row"><span>${esc(c.name)}</span><div class="bar-track"><div class="bar-fill" style="width:${(c.count / max) * 100}%"></div></div><b>${c.count}</b></div>`)
    .join("");
}

/* ---------------- Requests list ---------------- */
function currentFilters() {
  const [sort, dir] = $("sortBy").value.split("|");
  return new URLSearchParams({
    search: $("searchBox").value,
    status: $("statusFilter").value,
    category: $("categoryFilter").value,
    priority: $("priorityFilter").value,
    overdue: state.overdue,
    sort, dir,
  });
}

async function loadRequests() {
  const q = currentFilters();
  q.set("page", state.page);
  q.set("pageSize", state.pageSize);
  const { data } = await call(api + "/requests?" + q);
  if (!data) return;
  state.page = data.page;
  $("requestRows").innerHTML = data.items
    .map((x) => `<tr>
      <td><b class="request-id">${srId(x.id)}</b><small class="subject">${esc(x.subject)}</small></td>
      <td><b>${esc(x.studentName)}</b><small class="subject">${esc(x.enrollmentNo)}</small></td>
      <td><span class="category">${esc(x.category)}</span></td>
      <td>${fmtDate(x.createdAt)}</td>
      <td class="${x.isOverdue ? "due-overdue" : ""}">${fmtDate(x.dueDate)}${x.isOverdue ? "<small class='due-overdue'>Overdue</small>" : ""}</td>
      <td><span class="priority ${esc(x.priority.toLowerCase())}">${esc(x.priority)}</span></td>
      <td><span class="status ${esc(x.status.toLowerCase().replace(" ", "-"))}">${esc(x.status)}</span></td>
      <td><button class="view-btn" onclick="viewRequest(${x.id})">View ↗</button></td></tr>`)
    .join("");
  $("emptyState").hidden = data.total !== 0;
  $("pageInfo").textContent = data.total ? `Page ${data.page} of ${data.totalPages} · ${data.total} request${data.total > 1 ? "s" : ""}` : "";
  $("prevBtn").disabled = data.page <= 1;
  $("nextBtn").disabled = data.page >= data.totalPages;
}

let debounceTimer;
function debouncedLoad() {
  clearTimeout(debounceTimer);
  debounceTimer = setTimeout(resetPage, 250);
}
function resetPage() { state.page = 1; loadRequests(); }
function changePage(delta) { state.page += delta; loadRequests(); }
function filterOverdue(on = true) {
  state.overdue = on;
  $("overdueChip").hidden = !on;
  resetPage();
  if (on) $("requests").scrollIntoView();
}
function exportCsv() {
  const q = currentFilters();
  q.delete("sort"); q.delete("dir");
  window.location.href = api + "/requests/export?" + q;
}

async function refresh() {
  await Promise.all([loadDashboard(), loadRequests(), loadAnnouncements()]);
}

/* ---------------- Create request ---------------- */
function openModal(category) {
  $("requestModal").classList.add("open");
  $("requestModal").setAttribute("aria-hidden", "false");
  if (category) $("formCategory").value = category;
}
function closeModal() {
  $("requestModal").classList.remove("open");
  $("requestModal").setAttribute("aria-hidden", "true");
}
$("requestForm").addEventListener("submit", async (e) => {
  e.preventDefault();
  const data = Object.fromEntries(new FormData(e.target).entries());
  const res = await call(api + "/requests", jsonOpts("POST", data));
  if (!res.ok) return toast(errorText(res, "Please check the form details."));
  e.target.reset();
  closeModal();
  toast("Service request submitted successfully.");
  state.page = 1;
  await refresh();
});

/* ---------------- Request detail ---------------- */
function closeDetail() {
  $("detailModal").classList.remove("open");
  state.openId = null;
}
async function viewRequest(id) {
  const res = await call(`${api}/requests/${id}`);
  if (!res.ok) return toast("Request not found.");
  state.openId = id;
  renderDetail(res.data);
  $("detailModal").classList.add("open");
}
const sel = (current, options) => options.map((o) => `<option ${o === current ? "selected" : ""}>${o}</option>`).join("");

function renderDetail(x) {
  $("detailTitle").textContent = `Request ${srId(x.id)}`;
  const timeline = x.history
    .map((h) => `<li><b>${esc(h.status)}</b> <small>· ${fmtDateTime(h.at)}</small><p>${esc(h.note)}</p></li>`)
    .join("");
  const comments = x.comments.length
    ? x.comments
        .map((c) => `<div class="comment ${c.isStaff ? "staff" : ""}"><b>${esc(c.author)}</b>${c.isStaff ? '<span class="badge">STAFF</span>' : ""} <small>· ${fmtDateTime(c.createdAt)}</small><p>${esc(c.message)}</p></div>`)
        .join("")
    : "<small>No messages yet. Start the conversation below.</small>";

  let feedback = "";
  if (x.rating) {
    feedback = `<div class="box"><div class="stars-static">${"★".repeat(x.rating)}${"☆".repeat(5 - x.rating)}</div><p>${esc(x.feedback || "No written feedback.")}</p></div>`;
  } else if (x.status === "Resolved") {
    feedback = `<div class="box"><b>How was the service?</b>
      <div class="stars" id="stars">${[1, 2, 3, 4, 5].map((n) => `<button type="button" data-n="${n}" onclick="pickStar(${n})">★</button>`).join("")}</div>
      <textarea id="fbText" rows="2" maxlength="300" placeholder="Optional comments..."></textarea>
      <div class="modal-actions"><button class="primary small" onclick="submitFeedback(${x.id})">Submit Feedback</button></div></div>`;
  } else {
    feedback = "<small>Feedback becomes available once the request is resolved.</small>";
  }

  $("detailBody").innerHTML = `
    <div class="detail-grid">
      <div><small>STUDENT</small><b>${esc(x.studentName)}</b></div>
      <div><small>ENROLLMENT</small><b>${esc(x.enrollmentNo)}</b></div>
      <div><small>CATEGORY</small><b>${esc(x.category)}</b></div>
      <div><small>PRIORITY</small><b>${esc(x.priority)}</b></div>
      <div><small>STATUS</small><b>${esc(x.status)}</b></div>
      <div><small>ASSIGNED TO</small><b>${esc(x.assignedTo || "Unassigned")}</b></div>
      <div><small>SUBMITTED</small><b>${new Date(x.createdAt).toLocaleString("en-IN")}</b></div>
      <div><small>DUE BY</small><b class="${x.isOverdue ? "due-overdue" : ""}">${new Date(x.dueDate).toLocaleString("en-IN")}</b></div>
      <div><small>EMAIL</small><b>${esc(x.email)}</b></div>
      <div class="full"><small>SUBJECT</small><b>${esc(x.subject)}</b></div>
      <div class="full"><small>DESCRIPTION</small><p>${esc(x.description)}</p></div>
      <div class="full"><small>ADMIN REMARK</small><p>${esc(x.adminRemark || "No remarks added yet.")}</p></div>
    </div>

    <h3 class="section-title">Status Timeline</h3>
    <ul class="timeline">${timeline}</ul>

    <h3 class="section-title">Conversation</h3>
    <div id="commentList">${comments}</div>
    <div class="comment-form">
      <input id="cAuthor" maxlength="80" placeholder="Your name" value="Brij Sheth" />
      <textarea id="cMessage" rows="2" maxlength="400" placeholder="Write a message..."></textarea>
      <div class="row"><label><input type="checkbox" id="cStaff" /> Post as staff</label>
      <button class="primary small" onclick="postComment(${x.id})">Send Message</button></div>
    </div>

    <h3 class="section-title">Student Feedback</h3>
    ${feedback}

    <div class="admin-edit" style="margin-top:22px">
      <h3 style="margin-top:0">Staff Update (Demo)</h3>
      <div class="form-grid">
        <label>Status<select id="editStatus">${sel(x.status, ["Submitted", "In Progress", "Resolved", "Rejected"])}</select></label>
        <label>Priority<select id="editPriority">${sel(x.priority, ["Low", "Medium", "High"])}</select></label>
        <label class="full">Assigned To<input id="editAssignee" maxlength="60" placeholder="e.g. Network Team" value="${esc(x.assignedTo || "")}" /></label>
        <label class="full">Admin Remark<textarea id="editRemark" rows="2" maxlength="300">${esc(x.adminRemark || "")}</textarea></label>
      </div>
      <div class="modal-actions">
        <button class="danger" onclick="deleteRequest(${x.id})">Delete</button>
        <button class="primary" onclick="updateRequest(${x.id})">Save Update</button>
      </div>
    </div>`;
}

async function updateRequest(id) {
  const body = {
    status: $("editStatus").value,
    priority: $("editPriority").value,
    adminRemark: $("editRemark").value,
    assignedTo: $("editAssignee").value,
  };
  const res = await call(`${api}/requests/${id}`, jsonOpts("PUT", body));
  if (!res.ok) return toast(errorText(res, "Unable to update request."));
  toast("Request updated.");
  renderDetail(res.data);
  await refresh();
}
async function deleteRequest(id) {
  if (!confirm("Delete this service request?")) return;
  const res = await call(`${api}/requests/${id}`, { method: "DELETE" });
  if (!res.ok) return toast("Unable to delete request.");
  closeDetail();
  toast("Request deleted.");
  await refresh();
}
async function postComment(id) {
  const body = { author: $("cAuthor").value, message: $("cMessage").value, isStaff: $("cStaff").checked };
  const res = await call(`${api}/requests/${id}/comments`, jsonOpts("POST", body));
  if (!res.ok) return toast(errorText(res, "Unable to send message."));
  toast("Message sent.");
  renderDetail(res.data);
}
let pickedStar = 0;
function pickStar(n) {
  pickedStar = n;
  document.querySelectorAll("#stars button").forEach((b) => b.classList.toggle("on", Number(b.dataset.n) <= n));
}
async function submitFeedback(id) {
  if (!pickedStar) return toast("Please choose a star rating.");
  const res = await call(`${api}/requests/${id}/feedback`, jsonOpts("POST", { rating: pickedStar, feedback: $("fbText").value }));
  pickedStar = 0;
  if (!res.ok) return toast(errorText(res, "Unable to submit feedback."));
  toast("Thanks for your feedback!");
  renderDetail(res.data);
  loadDashboard();
}

/* ---------------- Announcements ---------------- */
async function loadAnnouncements() {
  const { data } = await call(api + "/announcements");
  if (!data) return;
  $("annList").innerHTML = data.length
    ? data
        .map((a) => `<div class="notice"><span class="notice-dot ${esc(a.level.toLowerCase())}"></span>
          <div><b>${esc(a.title)}</b><p>${esc(a.message)}</p><small>${esc(a.source)} · ${fmtDate(a.createdAt)}</small></div>
          <button class="del" title="Remove" onclick="deleteAnnouncement(${a.id})">×</button></div>`)
        .join("")
    : '<div class="empty">No announcements right now.</div>';
}
function toggleAnnForm() { $("annForm").hidden = !$("annForm").hidden; }
$("annForm").addEventListener("submit", async (e) => {
  e.preventDefault();
  const data = Object.fromEntries(new FormData(e.target).entries());
  const res = await call(api + "/announcements", jsonOpts("POST", data));
  if (!res.ok) return toast(errorText(res, "Unable to publish announcement."));
  e.target.reset();
  e.target.source.value = "Campus Services";
  e.target.hidden = true;
  toast("Announcement published.");
  loadAnnouncements();
});
async function deleteAnnouncement(id) {
  if (!confirm("Remove this announcement?")) return;
  const res = await call(`${api}/announcements/${id}`, { method: "DELETE" });
  if (res.ok) { toast("Announcement removed."); loadAnnouncements(); } else toast("Unable to remove announcement.");
}

/* ---------------- Misc ---------------- */
$("requestModal").addEventListener("click", (e) => { if (e.target === $("requestModal")) closeModal(); });
$("detailModal").addEventListener("click", (e) => { if (e.target === $("detailModal")) closeDetail(); });
document.addEventListener("keydown", (e) => { if (e.key === "Escape") { closeModal(); closeDetail(); } });

refresh();
