// Проверка веб-сокета без браузера: подключаемся, отправляем слова и "time", печатаем ответы сервера.
const ws = new WebSocket(process.argv[2] || "ws://localhost:8079/examples/websocket/chat");
const words = ["привет", "book", "time", "студент университет"];
ws.onopen = async () => {
  console.log("WebSocket connection opened");
  for (const w of words) { console.log("> " + w); ws.send(w); await new Promise(r => setTimeout(r, 700)); }
  setTimeout(() => { ws.close(); }, 800);
};
ws.onmessage = (m) => console.log("< " + m.data);
ws.onclose = () => { console.log("WebSocket closed"); process.exit(0); };
ws.onerror = (e) => { console.log("error", e.message || e); process.exit(1); };
