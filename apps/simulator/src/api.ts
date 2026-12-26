// The simulator's endpoints (docs/architecture.md 8), with the shapes of apps/api/openapi/v1.json.
const API = "/api/v1/simulator";
const NO_API = "No hay conexión con la API.";

export type Role = "OWNER" | "ADMIN" | "CASHIER" | "COURIER";

export interface Member {
  phone: string;
  name: string;
  roles: Role[];
}

export interface TestChannel {
  channelId: string;
  businessName: string;
  displayPhone: string;
  members: Member[];
}

export interface ReplyButton {
  id: string;
  title: string;
}

export interface ListRow {
  id: string;
  title: string;
  description: string | null;
}

export interface ReplyList {
  button: string;
  rows: ListRow[];
}

// A message of a chat as the history gives it. What the stream sends is an OUT message, drawn the same way.
export interface ChatMessage {
  id: string;
  direction: "IN" | "OUT";
  kind: string | null;
  text: string | null;
  buttons: ReplyButton[] | null;
  list: ReplyList | null;
  status: string | null;
  createdAt: string;
}

// A phone of the simulator: a number on a test channel.
export interface Phone {
  channelId: string;
  phone: string;
}

// What a person does in a chat: write, tap a button, choose a row of a list or send a photo with an optional caption.
export type Outgoing =
  | { type: "TEXT"; text: string }
  | { type: "BUTTON_REPLY" | "LIST_REPLY"; buttonId: string; text: string }
  | { type: "IMAGE"; text: string | null; image: File };

interface OutboundMessage {
  id: string;
  text: string;
  buttons: ReplyButton[] | null;
  list: ReplyList | null;
  createdAt: string;
}

interface Problem {
  detail?: string;
  errors?: Record<string, string[]>;
}

export async function listChannels(): Promise<TestChannel[]> {
  return (await call<{ items: TestChannel[] }>("GET", `${API}/channels`)).items;
}

export async function listMessages(phone: Phone): Promise<ChatMessage[]> {
  return (await call<{ items: ChatMessage[] }>("GET", `${API}/messages?${query(phone)}`)).items;
}

export function streamUrl(phone: Phone): string {
  return `${API}/stream?${query(phone)}`;
}

export function readOutbound(data: string): ChatMessage {
  const message = JSON.parse(data) as OutboundMessage;
  return { ...message, direction: "OUT", kind: null, status: null };
}

// The external id plays the part of WhatsApp's wamid: the same message sent twice is answered once.
export async function sendMessage(phone: Phone, message: Outgoing): Promise<string> {
  const content = message.type === "IMAGE" ? { ...message, image: await base64(message.image) } : message;
  const accepted = await call<{ messageId: string }>("POST", `${API}/messages`, {
    channelId: phone.channelId,
    from: phone.phone,
    externalId: `sim-${crypto.randomUUID()}`,
    ...content,
  });
  return accepted.messageId;
}

function query(phone: Phone): string {
  return new URLSearchParams({ channelId: phone.channelId, phone: phone.phone }).toString();
}

async function call<T>(method: string, url: string, body?: unknown): Promise<T> {
  let response: Response;
  try {
    response = await fetch(url, {
      method,
      headers: body === undefined ? undefined : { "Content-Type": "application/json" },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    throw new Error(NO_API);
  }

  const json: unknown = await response.json().catch(() => null);
  if (!response.ok) {
    // With the API down, Vite answers 5xx without Problem Details.
    throw new Error(problemOf(json) ?? (response.status >= 500 ? NO_API : `La API respondió ${response.status}.`));
  }

  return json as T;
}

// Problem Details (docs/conventions.md 3): the first error of a field, or the detail.
function problemOf(json: unknown): string | undefined {
  const problem = json as Problem | null;
  return Object.values(problem?.errors ?? {}).flat()[0] ?? problem?.detail;
}

function base64(file: File): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => {
      const dataUrl = reader.result as string;
      resolve(dataUrl.slice(dataUrl.indexOf(",") + 1));
    };
    reader.onerror = () => reject(new Error("No se pudo leer la imagen."));
    reader.readAsDataURL(file);
  });
}
