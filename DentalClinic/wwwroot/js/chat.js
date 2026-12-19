// wwwroot/js/chat.js
document.addEventListener('DOMContentLoaded', function () {
    const chatInput = document.getElementById('chat-input');
    const sendButton = document.getElementById('chat-send-btn');
    const chatContainer = document.getElementById('chat-container');
    const typingIndicator = document.getElementById('typing-indicator'); // Добавьте этот элемент в HTML, если хотите

    // 1. Создаем подключение к SignalR Hub
    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/chatHub") // Путь к нашему хабу
        .withAutomaticReconnect()
        .build();

    // 2. Обработчик получения сообщения от бота
    connection.on("ReceiveBotMessage", function (aiMessage) {
        appendMessage("Ассистент", aiMessage.text, "ai-message");
        if (typingIndicator) typingIndicator.style.display = "none";
    });

    // 3. Обработчик индикатора "печатает..."
    connection.on("BotTyping", function (isTyping) {
        if (typingIndicator) {
            typingIndicator.style.display = isTyping ? "block" : "none";
        }
    });

    // 4. Обработчик ошибок
    connection.on("OnError", function (errorMessage) {
        console.error("Ошибка чата:", errorMessage);
        appendMessage("Система", errorMessage, "error-message");
        if (typingIndicator) typingIndicator.style.display = "none";
    });

    // Запуск соединения
    connection.start().catch(function (err) {
        console.error("Ошибка подключения к SignalR: ", err);
    });

    // 5. Отправка сообщения при клике на кнопку
    if (sendButton && chatInput) {
        sendButton.addEventListener('click', async () => {
            const message = chatInput.value.trim();
            if (!message) return;

            // Показываем сообщение пользователя сразу
            appendMessage("Вы", message, "user-message");
            chatInput.value = '';

            // Отправляем сообщение на сервер через SignalR
            try {
                await connection.invoke("SendMessageToBot", message);
            } catch (err) {
                console.error("Ошибка отправки:", err);
                appendMessage("Система", "Не удалось отправить сообщение.", "error-message");
            }
        });
    }

    // Вспомогательная функция для добавления сообщения в DOM
    function appendMessage(sender, text, cssClass) {
        const msgDiv = document.createElement('div');
        msgDiv.className = `message ${cssClass}`;
        // Экранируем HTML для безопасности (защита от XSS)
        msgDiv.innerHTML = `<strong>${escapeHtml(sender)}:</strong> <p>${escapeHtml(text)}</p>`;
        chatContainer.appendChild(msgDiv);
        chatContainer.scrollTop = chatContainer.scrollHeight;
    }

    function escapeHtml(text) {
        if (!text) return text;
        return text
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#039;");
    }
});