using Olam.Core;

namespace Olam.History
{
    /// <summary>Тексты миссии «Топрак-кала: факт и реконструкция».</summary>
    public static class HistoryText
    {
        public static readonly LText MissionTitle = new(
            "Топрак-кала", "Topraqqal’a", "Toprak-Kala");

        public static readonly LText MissionQuestion = new(
            "Что мы знаем точно, а что только предполагаем?",
            "Nimani aniq bilamiz, nima faqat taxmin?",
            "What do we know for sure — and what do we only reconstruct?");

        public static readonly LText DoneTitle = new(
            "Макет собран", "Maket yig‘ildi", "Model rebuilt");

        public static readonly LText DoneBody = new(
            "Ты отличил руины от реконструкции и собрал стену. Так работает история в OLAM.",
            "Sen vayronalarni rekonstruksiyadan ajratding va devorni yig‘ding. OLAM’da tarix shunday ishlaydi.",
            "You told ruins from reconstruction and rebuilt a wall. That is how history works in OLAM.");

        public static readonly (string id, int required, LText title, LText hint)[] Steps =
        {
            ("learn_site", 1,
                new LText("Прочитай справку о крепости", "Qal’a haqidagi ma’lumotni o‘qi", "Read the fortress card"),
                new LText("Кликни табличку у руин", "Vayronalar yonidagi lavhani bosing", "Click the plaque by the ruins")),
            ("fact_recon", 1,
                new LText("Сравни руины и реконструкцию", "Vayrona va rekonstruksiyani solishtir", "Compare ruins and reconstruction"),
                new LText("Кликни переключатель эпох", "Davrlar tugmasini bosing", "Click the era switch")),
            ("place_piece", 4,
                new LText("Собери детали макета", "Maket qismlarini yig‘", "Place the model pieces"),
                new LText("Перетащи 4 детали в гнёзда", "4 qismni uyaga qo‘ying", "Drag 4 pieces into the slots")),
        };

        public static readonly LText SiteCardTitle = new(
            "Земляная крепость", "Loy qal’a", "Earthen fortress");
        public static readonly LText SiteCardBody = new(
            "Топрак-кала — дворец и город Хорезма первых веков н. э. Сейчас — глиняные холмы; план дворца узнали по раскопкам.",
            "Topraqqal’a — milodiy dastlabki asrlardagi Xorazm saroyi. Bugun — loy tepaliklar; reja qazishmalardan ma’lum.",
            "Toprak-Kala was a Khorezm palace-city in the early centuries CE. Today: clay mounds; the plan comes from excavations.");

        public static readonly LText EraCardTitle = new(
            "Факт или реконструкция", "Fakt yoki rekonstruksiya", "Fact or reconstruction");
        public static readonly LText EraCardBody = new(
            "Плотное — найдено археологами. Прозрачное — догадка учёных. В OLAM ты всегда видишь разницу.",
            "Zich — arxeologlar topgani. Shaffof — olimlar taxmini. OLAM’da farqni doim ko‘rasan.",
            "Solid = found by archaeologists. Translucent = scholarly guess. In OLAM you always see the difference.");

        public static readonly LText PieceCardTitle = new(
            "Кирпич за кирпичом", "G‘ishtma-g‘isht", "Brick by brick");
        public static readonly LText PieceCardBody = new(
            "Сырцовый кирпич сушили на солнце. Собери стену так же, как древние мастера — по гнёздам макета.",
            "Xom g‘isht quyoshda quritilgan. Devorni qadimgi ustalarga o‘xshab uyalar bo‘yicha yig‘.",
            "Sun-dried mud brick. Rebuild the wall slot by slot, like ancient builders.");
    }
}
