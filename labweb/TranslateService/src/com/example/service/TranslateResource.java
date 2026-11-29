package com.example.service;

import javax.ws.rs.GET;
import javax.ws.rs.Path;
import javax.ws.rs.Produces;
import javax.ws.rs.QueryParam;
import javax.ws.rs.core.MediaType;
import java.util.HashMap;
import java.util.Map;

// Лабораторная работа 11, вариант 2: web-сервис перевода с русского на английский и обратно.
// Адрес: http://localhost:8079/TranslateService/api/translate?text=привет
// Аннотации (@Path, @GET, @Produces) обязательны: по ним Jersey находит ресурс и метод.
@Path("/translate")
public class TranslateResource {

    // Словарь русский -> английский (маленький учебный словарь)
    private static final Map<String, String> RU_EN = new HashMap<>();
    // Обратный словарь английский -> русский (строится автоматически)
    private static final Map<String, String> EN_RU = new HashMap<>();

    static {
        String[][] pairs = {
            {"привет", "hello"}, {"пока", "bye"}, {"мир", "world"}, {"дом", "house"}, {"кот", "cat"},
            {"собака", "dog"}, {"книга", "book"}, {"вода", "water"}, {"хлеб", "bread"}, {"молоко", "milk"},
            {"школа", "school"}, {"университет", "university"}, {"студент", "student"}, {"учитель", "teacher"},
            {"компьютер", "computer"}, {"программа", "program"}, {"код", "code"}, {"сеть", "network"},
            {"сервер", "server"}, {"клиент", "client"}, {"время", "time"}, {"день", "day"}, {"ночь", "night"},
            {"утро", "morning"}, {"вечер", "evening"}, {"спасибо", "thank you"}, {"да", "yes"}, {"нет", "no"},
            {"я", "i"}, {"ты", "you"}, {"он", "he"}, {"она", "she"}, {"мы", "we"}, {"они", "they"},
            {"любить", "love"}, {"читать", "read"}, {"писать", "write"}, {"учить", "learn"}, {"работа", "work"},
            {"друг", "friend"}, {"семья", "family"}, {"город", "city"}, {"страна", "country"}, {"язык", "language"},
            {"красный", "red"}, {"синий", "blue"}, {"зелёный", "green"}, {"большой", "big"}, {"маленький", "small"},
            {"хороший", "good"}, {"плохой", "bad"}, {"новый", "new"}, {"старый", "old"}, {"один", "one"},
            {"два", "two"}, {"три", "three"}, {"солнце", "sun"}, {"луна", "moon"}, {"звезда", "star"}
        };
        for (String[] p : pairs) {
            RU_EN.put(p[0], p[1]);
            EN_RU.put(p[1], p[0]);
        }
    }

    @GET
    @Produces(MediaType.APPLICATION_JSON + "; charset=UTF-8")
    public String translate(@QueryParam("text") String text) {
        if (text == null || text.trim().isEmpty()) {
            return "{\"error\": \"parameter text is required\"}";
        }
        boolean toEnglish = hasCyrillic(text);                 // автоопределение направления
        String result = translateText(text, toEnglish);
        return "{\"text\": \"" + escape(text) + "\", \"direction\": \"" + (toEnglish ? "ru-en" : "en-ru")
                + "\", \"translation\": \"" + escape(result) + "\"}";
    }

    // Перевод по словам; незнакомое слово остаётся как есть
    static String translateText(String text, boolean toEnglish) {
        Map<String, String> dict = toEnglish ? RU_EN : EN_RU;
        StringBuilder sb = new StringBuilder();
        for (String word : text.trim().toLowerCase().split("\\s+")) {
            String t = dict.get(word);
            if (sb.length() > 0) sb.append(' ');
            sb.append(t != null ? t : word);
        }
        return sb.toString();
    }

    static boolean hasCyrillic(String s) {
        for (char c : s.toCharArray()) {
            if (c >= 'Ѐ' && c <= 'ӿ') return true;
        }
        return false;
    }

    private static String escape(String s) {
        return s.replace("\\", "\\\\").replace("\"", "\\\"");
    }
}
