package websocket.chat;

import java.io.IOException;
import java.net.URI;
import java.net.URLEncoder;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.time.LocalTime;
import java.time.format.DateTimeFormatter;
import java.util.Set;
import java.util.concurrent.CopyOnWriteArraySet;
import java.util.concurrent.atomic.AtomicInteger;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

import javax.websocket.OnClose;
import javax.websocket.OnError;
import javax.websocket.OnMessage;
import javax.websocket.OnOpen;
import javax.websocket.Session;
import javax.websocket.server.ServerEndpoint;

// Лабораторная работа 11, часть 2: веб-сокет (чат Tomcat) + веб-сервис перевода (вариант 2).
// Клиент отправляет слово - сервер обращается к веб-сервису TranslateService и рассылает перевод.
// Сообщение "time" возвращает текущее время (как в методичке).
@ServerEndpoint(value = "/websocket/chat")
public class ChatAnnotation {

    // Адрес веб-сервиса из части 1 (порт 8079 задан в server.xml)
    private static final String SERVICE_URL = "http://localhost:8079/TranslateService/api/translate?text=";
    private static final String GUEST_PREFIX = "Guest";
    private static final AtomicInteger connectionIds = new AtomicInteger(0);
    private static final Set<ChatAnnotation> connections = new CopyOnWriteArraySet<>();
    private static final HttpClient http = HttpClient.newHttpClient();
    private static final Pattern TRANSLATION = Pattern.compile("\"translation\": \"((?:[^\"\\\\]|\\\\.)*)\"");

    private final String nickname;
    private Session session;

    public ChatAnnotation() {
        nickname = GUEST_PREFIX + connectionIds.getAndIncrement();
    }

    @OnOpen
    public void start(Session session) {
        this.session = session;
        connections.add(this);
        String message = String.format("* %s %s", nickname, "has joined.");
        broadcast(message);
    }

    @OnClose
    public void end() {
        connections.remove(this);
        String message = String.format("* %s %s", nickname, "has disconnected.");
        broadcast(message);
    }

    @OnMessage
    public void incoming(String message) {
        // Проверяем, запрашивает ли клиент текущее время
        if ("time".equalsIgnoreCase(message.trim())) {
            broadcast("Current time: " + getCurrentTime());
        } else {
            // Остальные сообщения - слова для перевода через веб-сервис
            broadcast(String.format("%s: %s -> %s", nickname, message, translateViaService(message)));
        }
    }

    @OnError
    public void onError(Throwable t) {
        // Обработка ошибок
    }

    // Вызов веб-сервиса (GET /api/translate?text=...) и разбор поля "translation" из JSON
    private static String translateViaService(String text) {
        try {
            HttpRequest request = HttpRequest.newBuilder(
                    URI.create(SERVICE_URL + URLEncoder.encode(text.trim(), StandardCharsets.UTF_8))).GET().build();
            HttpResponse<String> response = http.send(request, HttpResponse.BodyHandlers.ofString(StandardCharsets.UTF_8));
            Matcher m = TRANSLATION.matcher(response.body());
            return m.find() ? m.group(1).replace("\\\"", "\"").replace("\\\\", "\\") : "(нет перевода)";
        } catch (Exception e) {
            return "(веб-сервис недоступен)";
        }
    }

    private static void broadcast(String msg) {
        for (ChatAnnotation client : connections) {
            try {
                synchronized (client) {
                    client.session.getBasicRemote().sendText(msg);
                }
            } catch (IOException e) {
                connections.remove(client);
                try {
                    client.session.close();
                } catch (IOException e1) {
                    // игнорируем
                }
                String message = String.format("* %s %s", client.nickname, "has been disconnected.");
                broadcast(message);
            }
        }
    }

    private static String getCurrentTime() {
        DateTimeFormatter formatter = DateTimeFormatter.ofPattern("HH:mm:ss");
        return LocalTime.now().format(formatter);
    }
}
