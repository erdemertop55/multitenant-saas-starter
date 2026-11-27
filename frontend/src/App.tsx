import { useEffect, useState } from "react";
import * as api from "./api";
import type { Project, TaskItem } from "./api";

export function App() {
  const [loggedIn, setLoggedIn] = useState(false);
  const [tenant, setTenant] = useState("acme");
  const [email, setEmail] = useState("admin@acme.test");
  const [password, setPassword] = useState("Passw0rd!");
  const [error, setError] = useState("");

  async function handleLogin(e: React.FormEvent) {
    e.preventDefault();
    setError("");
    api.setTenant(tenant);
    try {
      await api.login(email, password);
      setLoggedIn(true);
    } catch {
      setError("Login failed. Check tenant and credentials.");
    }
  }

  if (!loggedIn) {
    return (
      <div style={styles.page}>
        <form onSubmit={handleLogin} style={styles.card}>
          <h1 style={styles.h1}>Multi-tenant SaaS</h1>
          <p style={styles.muted}>Try tenant <code>acme</code> or <code>globex</code> (same password).</p>
          <label style={styles.label}>Tenant</label>
          <input style={styles.input} value={tenant} onChange={(e) => setTenant(e.target.value)} />
          <label style={styles.label}>Email</label>
          <input style={styles.input} value={email} onChange={(e) => setEmail(e.target.value)} />
          <label style={styles.label}>Password</label>
          <input style={styles.input} type="password" value={password} onChange={(e) => setPassword(e.target.value)} />
          {error && <p style={styles.error}>{error}</p>}
          <button style={styles.button} type="submit">Sign in</button>
        </form>
      </div>
    );
  }

  return <Dashboard tenant={tenant} onLogout={() => { api.logout(); setLoggedIn(false); }} />;
}

function Dashboard({ tenant, onLogout }: { tenant: string; onLogout: () => void }) {
  const [projects, setProjects] = useState<Project[]>([]);
  const [active, setActive] = useState<Project | null>(null);
  const [tasks, setTasks] = useState<TaskItem[]>([]);
  const [newProject, setNewProject] = useState("");
  const [newTask, setNewTask] = useState("");

  useEffect(() => { api.listProjects().then(setProjects); }, []);
  useEffect(() => { if (active) api.listTasks(active.id).then(setTasks); }, [active]);

  async function addProject() {
    if (!newProject.trim()) return;
    const p = await api.createProject(newProject.trim());
    setProjects([...projects, p]); setNewProject("");
  }
  async function addTask() {
    if (!active || !newTask.trim()) return;
    const t = await api.createTask(active.id, newTask.trim());
    setTasks([...tasks, t]); setNewTask("");
  }
  async function toggle(t: TaskItem) {
    const u = await api.toggleTask(t.id);
    setTasks(tasks.map((x) => (x.id === u.id ? u : x)));
  }

  return (
    <div style={styles.page}>
      <div style={{ ...styles.card, width: 640 }}>
        <div style={styles.row}>
          <h1 style={styles.h1}>{tenant} workspace</h1>
          <button style={styles.linkBtn} onClick={onLogout}>Sign out</button>
        </div>

        <div style={styles.row}>
          <input style={styles.input} placeholder="New project" value={newProject}
            onChange={(e) => setNewProject(e.target.value)} />
          <button style={styles.button} onClick={addProject}>Add</button>
        </div>

        <div style={styles.cols}>
          <ul style={styles.list}>
            {projects.map((p) => (
              <li key={p.id}>
                <button style={{ ...styles.linkBtn, fontWeight: active?.id === p.id ? 700 : 400 }}
                  onClick={() => setActive(p)}>{p.name}</button>
              </li>
            ))}
          </ul>

          <div style={{ flex: 1 }}>
            {active ? (
              <>
                <div style={styles.row}>
                  <input style={styles.input} placeholder="New task" value={newTask}
                    onChange={(e) => setNewTask(e.target.value)} />
                  <button style={styles.button} onClick={addTask}>Add</button>
                </div>
                <ul style={styles.list}>
                  {tasks.map((t) => (
                    <li key={t.id}>
                      <label style={{ textDecoration: t.done ? "line-through" : "none", cursor: "pointer" }}>
                        <input type="checkbox" checked={t.done} onChange={() => toggle(t)} /> {t.title}
                      </label>
                    </li>
                  ))}
                </ul>
              </>
            ) : <p style={styles.muted}>Select a project.</p>}
          </div>
        </div>
      </div>
    </div>
  );
}

const styles: Record<string, React.CSSProperties> = {
  page: { minHeight: "100vh", display: "grid", placeItems: "center", background: "#0f172a", fontFamily: "system-ui, sans-serif" },
  card: { background: "#fff", padding: 28, borderRadius: 14, width: 360, boxShadow: "0 10px 40px rgba(0,0,0,.3)" },
  h1: { fontSize: 20, margin: "0 0 4px" },
  muted: { color: "#64748b", fontSize: 13 },
  label: { display: "block", fontSize: 12, color: "#475569", margin: "10px 0 3px" },
  input: { width: "100%", padding: "8px 10px", border: "1px solid #cbd5e1", borderRadius: 8, fontSize: 14 },
  button: { padding: "8px 14px", background: "#2563eb", color: "#fff", border: 0, borderRadius: 8, cursor: "pointer", fontSize: 14 },
  linkBtn: { background: "none", border: 0, color: "#2563eb", cursor: "pointer", fontSize: 14, padding: 0 },
  error: { color: "#dc2626", fontSize: 13, marginTop: 8 },
  row: { display: "flex", gap: 8, alignItems: "center", justifyContent: "space-between", marginTop: 12 },
  cols: { display: "flex", gap: 20, marginTop: 16 },
  list: { listStyle: "none", padding: 0, margin: 0, display: "flex", flexDirection: "column", gap: 6, minWidth: 160 },
};
