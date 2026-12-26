import { useEffect, useLayoutEffect, useRef, useState, type FormEvent } from "react";
import type { ListRow, Outgoing, ReplyList, TestChannel } from "./api";
import { MessageLine } from "./message-line";
import { roleNames } from "./roles";
import { useChat } from "./use-chat";

interface ChatViewProps {
  channel: TestChannel;
  phone: string;
  away?: boolean;
  onPopOut?: () => void;
}

// The chat of one number with the business: a member of the team, with their roles, or any other number, a customer.
export function ChatView({ channel, phone, away = false, onPopOut }: ChatViewProps) {
  const member = channel.members.find(m => m.phone === phone);
  const { lines, busy, problem, send } = useChat(channel.channelId, phone, !away);
  const [list, setList] = useState<ReplyList | null>(null);
  const messages = useRef<HTMLDivElement>(null);

  useLayoutEffect(() => {
    messages.current?.scrollTo({ top: messages.current.scrollHeight });
  }, [lines.length, away]);

  const trouble = away ? null : problem;
  const typing = !away && busy;
  const chooseRow = (row: ListRow) => {
    setList(null);
    void send({ type: "LIST_REPLY", buttonId: row.id, text: row.title });
  };

  return (
    <section className={member ? "chat" : "chat customer"}>
      <header className="chat-header">
        <div className="chat-title">
          <div className="chat-name">
            {member?.name ?? "Cliente"}
            {member && <span className="chat-role">{roleNames(member.roles)}</span>}
          </div>
          <div className={`chat-status${trouble ? " problem" : typing ? " busy" : ""}`}>{trouble ?? (typing ? "escribiendo…" : phone)}</div>
        </div>
        {onPopOut && !away && (
          <button type="button" className="pop-out" onClick={onPopOut}>
            Abrir aparte
          </button>
        )}
      </header>
      {away ? (
        <p className="away-note">Este chat está abierto en otra ventana. Cuando la cierre, vuelve aquí.</p>
      ) : (
        <>
          <div className="messages" ref={messages} role="log">
            {lines.map(line => (
              <MessageLine key={line.id} line={line} onSend={send} onOpenList={setList} />
            ))}
          </div>
          <Composer onSend={send} />
          {list && <ListSheet list={list} onChoose={chooseRow} onClose={() => setList(null)} />}
        </>
      )}
    </section>
  );
}

// Enter sends; Shift+Enter starts a new line. With an image, the text goes as its caption.
function Composer({ onSend }: { onSend: (message: Outgoing) => Promise<boolean> }) {
  const [text, setText] = useState("");
  const [image, setImage] = useState<File | null>(null);
  const [sending, setSending] = useState(false);
  const input = useRef<HTMLTextAreaElement>(null);
  const picker = useRef<HTMLInputElement>(null);

  const clearImage = () => {
    setImage(null);
    if (picker.current) {
      picker.current.value = "";
    }
  };

  const submit = async (event?: FormEvent) => {
    event?.preventDefault();
    const written = text.trim();
    if (sending || (!written && !image)) {
      return;
    }

    setSending(true);
    const sent = await onSend(image ? { type: "IMAGE", text: written || null, image } : { type: "TEXT", text: written });
    setSending(false);
    if (sent) {
      setText("");
      clearImage();
    }

    input.current?.focus();
  };

  return (
    <form className="composer" onSubmit={event => void submit(event)}>
      {image && (
        <div className="attachment">
          <span>Imagen: {image.name}</span>
          <button type="button" onClick={clearImage}>
            Quitar
          </button>
        </div>
      )}
      <label className="attach">
        Imagen
        <input ref={picker} type="file" accept="image/jpeg,image/png" onChange={event => setImage(event.target.files?.[0] ?? null)} />
      </label>
      <textarea
        ref={input}
        rows={1}
        value={text}
        placeholder="Escriba un mensaje"
        aria-label="Mensaje"
        onChange={event => setText(event.target.value)}
        onKeyDown={event => {
          if (event.key === "Enter" && !event.shiftKey && !event.nativeEvent.isComposing) {
            event.preventDefault();
            void submit();
          }
        }}
      />
      <button type="submit" className="send" disabled={sending}>
        Enviar
      </button>
    </form>
  );
}

// The rows of a list over the chat, as WhatsApp opens them; choosing one sends it.
function ListSheet({ list, onChoose, onClose }: { list: ReplyList; onChoose: (row: ListRow) => void; onClose: () => void }) {
  const first = useRef<HTMLButtonElement>(null);
  useEffect(() => first.current?.focus(), []);

  return (
    <div
      className="sheet"
      onClick={event => event.target === event.currentTarget && onClose()}
      onKeyDown={event => event.key === "Escape" && onClose()}
    >
      <div className="sheet-panel" role="dialog" aria-label={list.button}>
        <div className="sheet-head">
          <strong>{list.button}</strong>
          <button type="button" className="sheet-close" onClick={onClose}>
            Cerrar
          </button>
        </div>
        {list.rows.map((row, index) => (
          <button key={row.id} ref={index === 0 ? first : undefined} type="button" className="sheet-row" onClick={() => onChoose(row)}>
            <span className="sheet-row-title">{row.title}</span>
            {row.description && <span className="sheet-row-description">{row.description}</span>}
          </button>
        ))}
      </div>
    </div>
  );
}
