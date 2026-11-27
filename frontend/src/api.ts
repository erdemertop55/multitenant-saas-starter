// Thin API client. The tenant is sent on every request via the X-Tenant header,
// mirroring what a subdomain would do in production.
export interface Project { id: string; name: string; }
export interface TaskItem { id: string; title: string; done: boolean; projectId: string; }

let token: string | null = null;
let tenant = "acme";

export function setTenant(slug: string) { tenant = slug; }
export function getTenant() { return tenant; }

function headers(json = false): HeadersInit {
  const h: Record<string, string> = { "X-Tenant": tenant };
  if (json) h["Content-Type"] = "application/json";
  if (token) h["Authorization"] = `Bearer ${token}`;
  return h;
}

export async function login(email: string, password: string): Promise<void> {
  const res = await fetch("/api/auth/login", {
    method: "POST",
    headers: headers(true),
    body: JSON.stringify({ email, password }),
  });
  if (!res.ok) throw new Error("Login failed");
  token = (await res.json()).token;
}

export function isLoggedIn() { return token !== null; }
export function logout() { token = null; }

export async function listProjects(): Promise<Project[]> {
  const res = await fetch("/api/projects", { headers: headers() });
  if (!res.ok) throw new Error("Failed to load projects");
  return res.json();
}

export async function createProject(name: string): Promise<Project> {
  const res = await fetch("/api/projects", {
    method: "POST", headers: headers(true), body: JSON.stringify({ name }),
  });
  if (!res.ok) throw new Error("Failed to create project");
  return res.json();
}

export async function listTasks(projectId: string): Promise<TaskItem[]> {
  const res = await fetch(`/api/projects/${projectId}/tasks`, { headers: headers() });
  if (!res.ok) throw new Error("Failed to load tasks");
  return res.json();
}

export async function createTask(projectId: string, title: string): Promise<TaskItem> {
  const res = await fetch(`/api/projects/${projectId}/tasks`, {
    method: "POST", headers: headers(true), body: JSON.stringify({ title }),
  });
  if (!res.ok) throw new Error("Failed to create task");
  return res.json();
}

export async function toggleTask(taskId: string): Promise<TaskItem> {
  const res = await fetch(`/api/tasks/${taskId}/toggle`, { method: "PUT", headers: headers() });
  if (!res.ok) throw new Error("Failed to toggle task");
  return res.json();
}
