// Показывает нужные пункты навигации в зависимости от действующей серверной сессии.
document.addEventListener("DOMContentLoaded", async () => {
    const profileLink = document.querySelector('[data-auth-link="profile"]');
    const loginLinks = document.querySelectorAll('[data-auth-link="login"], [data-auth-link="register"]');

    // До ответа сервера профиль скрыт, а ссылки входа и регистрации видимы.
    if (profileLink) {
        profileLink.hidden = true;
        profileLink.setAttribute("aria-hidden", "true");
    }

    try {
        const response = await fetch("/Wiki/SessionStatus", {
            method: "GET",
            credentials: "same-origin",
            cache: "no-store"
        });
        if (!response.ok) return;

        const authenticated = (await response.text()).trim() === "authenticated";
        if (profileLink) {
            profileLink.hidden = !authenticated;
            profileLink.setAttribute("aria-hidden", String(!authenticated));
        }
        loginLinks.forEach(link => {
            link.hidden = authenticated;
            link.setAttribute("aria-hidden", String(authenticated));
        });
    } catch (error) {
        console.warn("Не удалось проверить состояние входа:", error);
    }
});
