import { Fragment, type ReactNode } from "react";
import type { ChatMessage, Outgoing, ReplyList } from "./api";
import type { ChatLine } from "./use-chat";

const clock = new Intl.DateTimeFormat("es-CO", { hour: "numeric", minute: "2-digit" });

const CHOICES: Record<string, string> = { BUTTON_REPLY: "Botón", LIST_REPLY: "Lista" };

interface MessageLineProps {
  line: ChatLine;
  onSend: (message: Outgoing) => void;
  onOpenList: (list: ReplyList) => void;
}

// Draws the message as it arrives (docs/architecture.md 7): the page decides nothing about it.
export function MessageLine({ line, onSend, onOpenList }: MessageLineProps) {
  if (line.direction === "NOTE") {
    return <p className="note">{line.text}</p>;
  }

  const fromPerson = line.direction === "IN";
  return (
    <div className={`message ${fromPerson ? "from-person" : "from-qinti"}`}>
      <div className="bubble">
        {fromPerson && line.kind && CHOICES[line.kind] && <span className="choice">{CHOICES[line.kind]}</span>}
        {fromPerson && line.kind === "IMAGE" && <div className="image">Imagen adjunta</div>}
        {line.text && <div className="text">{formatted(line.text)}</div>}
        <span className="time">{clock.format(new Date(line.createdAt))}</span>
      </div>
      <Replies message={line} onSend={onSend} onOpenList={onOpenList} />
    </div>
  );
}

function Replies({ message, onSend, onOpenList }: { message: ChatMessage } & Omit<MessageLineProps, "line">) {
  const { buttons, list } = message;
  if (buttons) {
    return (
      <div className="replies">
        {buttons.map(button => (
          <button
            key={button.id}
            type="button"
            className="reply"
            onClick={() => onSend({ type: "BUTTON_REPLY", buttonId: button.id, text: button.title })}
          >
            {button.title}
          </button>
        ))}
      </div>
    );
  }

  return list ? (
    <div className="replies">
      <button type="button" className="reply list-open" onClick={() => onOpenList(list)}>
        {list.button}
      </button>
    </div>
  ) : null;
}

// WhatsApp's bold: *text*, without a space right inside the asterisks.
function formatted(text: string): ReactNode[] {
  return text
    .split(/(\*[^*\n]+\*)/)
    .filter(Boolean)
    .map((part, index) => {
      const bold = /^\*(\S(?:.*\S)?)\*$/.exec(part);
      return bold ? <strong key={index}>{bold[1]}</strong> : <Fragment key={index}>{part}</Fragment>;
    });
}
