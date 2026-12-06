--
-- PostgreSQL database dump
--

-- Dumped from database version 18.6
-- Dumped by pg_dump version 18.6

-- Started on 2026-12-06 15:46:14

SET statement_timeout = 0;
SET lock_timeout = 0;
SET idle_in_transaction_session_timeout = 0;
SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SELECT pg_catalog.set_config('search_path', '', false);
SET check_function_bodies = false;
SET xmloption = content;
SET client_min_messages = warning;
SET row_security = off;

SET default_tablespace = '';

SET default_table_access_method = heap;

--
-- TOC entry 219 (class 1259 OID 16652)
-- Name: Favorites; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."Favorites" (
    "Id" integer NOT NULL,
    "UserId" integer NOT NULL,
    "GameCardId" integer NOT NULL,
    "CreatedAt" timestamp with time zone DEFAULT CURRENT_TIMESTAMP NOT NULL,
    "Note" character varying(250) DEFAULT ''::character varying NOT NULL,
    "IsPinned" boolean DEFAULT false NOT NULL
);


ALTER TABLE public."Favorites" OWNER TO postgres;

--
-- TOC entry 220 (class 1259 OID 16664)
-- Name: Favorites_Id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public."Favorites_Id_seq"
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER SEQUENCE public."Favorites_Id_seq" OWNER TO postgres;

--
-- TOC entry 5057 (class 0 OID 0)
-- Dependencies: 220
-- Name: Favorites_Id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public."Favorites_Id_seq" OWNED BY public."Favorites"."Id";


--
-- TOC entry 221 (class 1259 OID 16665)
-- Name: GameCards; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."GameCards" (
    "Id" integer NOT NULL,
    "Name" character varying(80) NOT NULL,
    "Type" character varying(40) NOT NULL,
    "Description" character varying(500) DEFAULT ''::character varying NOT NULL,
    "ImagePath" character varying(250) DEFAULT ''::character varying NOT NULL
);


ALTER TABLE public."GameCards" OWNER TO postgres;

--
-- TOC entry 222 (class 1259 OID 16677)
-- Name: GameCards_Id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public."GameCards_Id_seq"
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER SEQUENCE public."GameCards_Id_seq" OWNER TO postgres;

--
-- TOC entry 5058 (class 0 OID 0)
-- Dependencies: 222
-- Name: GameCards_Id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public."GameCards_Id_seq" OWNED BY public."GameCards"."Id";


--
-- TOC entry 223 (class 1259 OID 16678)
-- Name: GameRules; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."GameRules" (
    "Id" integer NOT NULL,
    "Title" character varying(100) NOT NULL,
    "Category" character varying(50) NOT NULL,
    "Text" character varying(1000) NOT NULL
);


ALTER TABLE public."GameRules" OWNER TO postgres;

--
-- TOC entry 224 (class 1259 OID 16687)
-- Name: GameRules_Id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public."GameRules_Id_seq"
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER SEQUENCE public."GameRules_Id_seq" OWNER TO postgres;

--
-- TOC entry 5059 (class 0 OID 0)
-- Dependencies: 224
-- Name: GameRules_Id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public."GameRules_Id_seq" OWNED BY public."GameRules"."Id";


--
-- TOC entry 225 (class 1259 OID 16688)
-- Name: Users; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."Users" (
    "Id" integer NOT NULL,
    "Login" character varying(24) NOT NULL,
    "Email" character varying(254) NOT NULL,
    "PasswordHash" character varying(250) NOT NULL,
    "Role" character varying(10) DEFAULT 'User'::character varying NOT NULL,
    "CreatedAt" timestamp with time zone DEFAULT CURRENT_TIMESTAMP NOT NULL,
    CONSTRAINT "Users_Role_check" CHECK ((("Role")::text = ANY (ARRAY[('User'::character varying)::text, ('Admin'::character varying)::text])))
);


ALTER TABLE public."Users" OWNER TO postgres;

--
-- TOC entry 226 (class 1259 OID 16702)
-- Name: Users_Id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public."Users_Id_seq"
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER SEQUENCE public."Users_Id_seq" OWNER TO postgres;

--
-- TOC entry 5060 (class 0 OID 0)
-- Dependencies: 226
-- Name: Users_Id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public."Users_Id_seq" OWNED BY public."Users"."Id";


--
-- TOC entry 4871 (class 2604 OID 16703)
-- Name: Favorites Id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Favorites" ALTER COLUMN "Id" SET DEFAULT nextval('public."Favorites_Id_seq"'::regclass);


--
-- TOC entry 4875 (class 2604 OID 16704)
-- Name: GameCards Id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."GameCards" ALTER COLUMN "Id" SET DEFAULT nextval('public."GameCards_Id_seq"'::regclass);


--
-- TOC entry 4878 (class 2604 OID 16705)
-- Name: GameRules Id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."GameRules" ALTER COLUMN "Id" SET DEFAULT nextval('public."GameRules_Id_seq"'::regclass);


--
-- TOC entry 4879 (class 2604 OID 16706)
-- Name: Users Id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Users" ALTER COLUMN "Id" SET DEFAULT nextval('public."Users_Id_seq"'::regclass);


--
-- TOC entry 5044 (class 0 OID 16652)
-- Dependencies: 219
-- Data for Name: Favorites; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public."Favorites" ("Id", "UserId", "GameCardId", "CreatedAt", "Note", "IsPinned") VALUES (5, 2, 3, '2026-11-27 22:50:38.661637+03', '', false);
INSERT INTO public."Favorites" ("Id", "UserId", "GameCardId", "CreatedAt", "Note", "IsPinned") VALUES (8, 1, 9, '2026-11-28 10:44:45.594567+03', '', false);
INSERT INTO public."Favorites" ("Id", "UserId", "GameCardId", "CreatedAt", "Note", "IsPinned") VALUES (10, 1, 14, '2026-11-28 10:44:48.128588+03', '', false);


--
-- TOC entry 5046 (class 0 OID 16665)
-- Dependencies: 221
-- Data for Name: GameCards; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (21, 'Замри!', 'Карта действия', 'Изображение карточки из предоставленного набора.', 'cards/card_021.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (16, 'Перевод стрелок + Замри!', 'Карта действия', 'Изображение карточки из предоставленного набора.', 'cards/card_016.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (24, 'Карточка 024', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_024.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (83, 'Замри!', 'Карта действия', 'Изображение карточки из предоставленного набора.', 'cards/card_083.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (82, 'Замри!', 'Карта действия', 'Изображение карточки из предоставленного набора.', 'cards/card_082.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (81, 'Замри!', 'Карта действия', 'Изображение карточки из предоставленного набора.', 'cards/card_081.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (71, 'Перевод стрелок + Замри!', 'Карта действия', 'Изображение карточки из предоставленного набора.', 'cards/card_071.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (72, 'Перевод стрелок + Замри!', 'Карта действия', 'Изображение карточки из предоставленного набора.', 'cards/card_072.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (73, 'Карточка', 'Обложка', 'Изображение карточки из предоставленного набора.', 'cards/card_073.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (80, 'Замри!', 'Карта действия', 'Изображение карточки из предоставленного набора.', 'cards/card_080.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (75, 'Перевод стрелок + Замри!', 'Карта действия', 'Изображение карточки из предоставленного набора.', 'cards/card_075.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (77, 'Перевод стрелок + Замри!', 'Карта действия', 'Изображение карточки из предоставленного набора.', 'cards/card_077.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (86, 'Тёмный Властелин 2', 'Карты испепеляющего взора', 'Изображение карточки из предоставленного набора.', 'cards/card_086.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (84, 'Гоблин', 'Рубашка', 'Изображение карточки из предоставленного набора.', 'cards/card_084.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (76, 'Перевод стрелок', 'Карта действия', 'Изображение карточки из предоставленного набора.', 'cards/card_076.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (78, 'Перевод стрелок', 'Карта действия', 'Изображение карточки из предоставленного набора.', 'cards/card_078.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (79, 'Перевод стрелок', 'Карта действия', 'Изображение карточки из предоставленного набора.', 'cards/card_079.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (85, 'Тёмный Властелин 1', 'Карты испепеляющего взора', 'Изображение карточки из предоставленного набора.', 'cards/card_085.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (74, 'Перевод стрелок', 'Карта действия', 'Изображение карточки из предоставленного набора.', 'cards/card_074.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (101, 'Перевод стрелок', 'Карта действия', 'Изображение карточки из предоставленного набора.', 'cards/card_101.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (108, 'Перевод стрелок', 'Карта действия', 'Изображение карточки из предоставленного набора.', 'cards/card_108.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (116, 'Перевод стрелок + Замри!', 'Карта действия', 'Изображение карточки из предоставленного набора.', 'cards/card_116.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (87, 'Тёмный Властелин 3', 'Карты испепеляющего взора', 'Изображение карточки из предоставленного набора.', 'cards/card_087.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (1, 'Счастливая деревня', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_001.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (103, 'Карточка 103', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_103.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (2, 'Древнее дерево', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_002.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (3, 'Цветная палочка', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_003.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (4, 'Магический посох', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_004.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (5, 'Плащ волшебника', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_005.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (6, 'Фонарь', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_006.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (7, 'Психо-лодья', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_007.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (8, 'Тёмное подземелье', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_008.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (96, 'Факел', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_096.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (9, 'Каменный идол', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_009.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (10, 'Мост через реку', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_010.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (11, 'Верзила', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_011.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (12, 'Рогатый шлем', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_012.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (13, 'Ассасин', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_013.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (14, 'Тупоголовый воин', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_014.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (15, 'Хрустальный шар', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_015.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (17, 'Королева-мумия', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_017.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (18, 'Море', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_018.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (19, 'Растворимый меч', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_019.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (20, 'Оглушительные штуки', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_020.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (22, 'Вампир', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_022.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (23, 'Ветер', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_023.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (25, 'Женщина-кошка', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_025.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (26, 'Заряженные магией кинжалы', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_026.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (27, 'Шахта', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_027.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (28, 'Дева в беде', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_028.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (29, 'Предатель', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_029.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (30, 'Тёмный лес', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_030.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (31, 'Сон-трава', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_031.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (32, 'Не то место', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_032.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (33, 'Пугало', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_033.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (34, 'Летающий город', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_034.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (35, 'Паромщик', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_035.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (36, 'Путь-дорога', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_036.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (37, 'Каменный гигант', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_037.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (38, 'Золото!', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_038.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (39, 'Модные башмачки', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_039.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (40, 'Невероятный свиток', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_040.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (41, 'Карта', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_041.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (42, 'Крошечный стражник', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_042.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (43, 'Пропущенная встреча', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_043.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (44, 'Смерть', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_044.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (45, 'Тупой гоблин', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_045.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (46, 'Дракон', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_046.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (47, 'Смерч', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_047.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (48, 'Дверь', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_048.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (49, 'Песчаная буря', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_049.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (50, 'Старый вальтар', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_050.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (51, 'Мерзкий прислужник', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_051.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (52, 'Язвительные суккубы', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_052.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (53, 'Операционный стол', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_053.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (54, 'Ключ', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_054.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (55, 'Морской змей', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_055.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (56, 'Молния', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_056.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (57, 'Жуткий бармен', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_057.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (58, 'Молчаливый наблюдатель', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_058.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (59, 'Тихая речка', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_059.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (60, 'Умный пират', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_060.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (61, 'Самый монстроидный монстр', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_061.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (62, 'Инквизиция', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_062.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (63, 'Огромный стражник', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_063.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (64, 'Портал между измерениями', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_064.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (65, 'Живая стена', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_065.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (66, 'Невообразимый артефакт', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_066.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (67, 'Гвозди', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_067.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (68, 'Профильный торгаш', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_068.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (69, 'Злобная эльфийка', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_069.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (70, 'Обкуренные убийцы', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_070.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (89, 'Колодец', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_089.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (90, 'Одержимая девица', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_090.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (91, 'Душевное мясо', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_091.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (92, 'Ненасытный монстр', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_092.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (93, 'Летучий корабль', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_093.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (94, 'Старый хищник', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_094.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (95, 'Экзотическая краса', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_095.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (97, 'Район с дурной славой', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_097.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (98, 'Восточный колдун', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_098.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (99, 'Заброшенный проход', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_099.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (100, 'Одинокая башня', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_100.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (102, 'Демоническая пирамида', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_102.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (104, 'Чёрный рыцарь', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_104.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (105, 'Железный человек', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_105.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (106, 'Разумный меч', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_106.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (107, 'Хорошая выпивка', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_107.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (109, 'Череп', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_109.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (110, 'Наличные деньги', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_110.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (111, 'Окно в мир', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_111.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (112, 'Воюющая сила', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_112.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (113, 'Нестабильный шар', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_113.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (114, 'Летающая метла', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_114.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (115, 'Бесплодная пустыня', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_115.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (117, 'Страшный призрак', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_117.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (118, 'Тёмное поместье', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_118.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (119, 'Лестница', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_119.jpg');
INSERT INTO public."GameCards" ("Id", "Name", "Type", "Description", "ImagePath") VALUES (120, 'Ценная корона', 'Карта намёка', 'Изображение карточки из предоставленного набора.', 'cards/card_120.jpg');


--
-- TOC entry 5048 (class 0 OID 16678)
-- Dependencies: 223
-- Data for Name: GameRules; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public."GameRules" ("Id", "Title", "Category", "Text") VALUES (1, 'Начало партии', 'Подготовка', 'Игроки получают карты и начинают рассказ о неудаче.');
INSERT INTO public."GameRules" ("Id", "Title", "Category", "Text") VALUES (2, 'Объяснение', 'Игровой процесс', 'Игрок объясняет свои действия Тёмному Властелину, используя карты оправданий и подсказок.');


--
-- TOC entry 5050 (class 0 OID 16688)
-- Dependencies: 225
-- Data for Name: Users; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public."Users" ("Id", "Login", "Email", "PasswordHash", "Role", "CreatedAt") VALUES (1, 'admin', 'admin@yesdarklord.local', 'pbkdf2-sha256$210000$WWVzRGFya0xvcmRBZG1pblNhbHQyMDI2$xaIfgOopjQDSuKwTp4kocq7plpyK3WfMXPgzwfJL92U=', 'Admin', '2026-11-26 23:35:27.586421+03');
INSERT INTO public."Users" ("Id", "Login", "Email", "PasswordHash", "Role", "CreatedAt") VALUES (2, 'gfdgdfg', '3gvfd@gfd', 'pbkdf2-sha256$210000$gZglyP7h88WeMDZpLWvYCg==$JjJDGtV0e46I8GlVK3nwfGmjc+2kmrB3BQG0L2E/c7Q=', 'User', '2026-11-26 23:37:15.299216+03');


--
-- TOC entry 5061 (class 0 OID 0)
-- Dependencies: 220
-- Name: Favorites_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."Favorites_Id_seq"', 10, true);


--
-- TOC entry 5062 (class 0 OID 0)
-- Dependencies: 222
-- Name: GameCards_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."GameCards_Id_seq"', 121, true);


--
-- TOC entry 5063 (class 0 OID 0)
-- Dependencies: 224
-- Name: GameRules_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."GameRules_Id_seq"', 3, true);


--
-- TOC entry 5064 (class 0 OID 0)
-- Dependencies: 226
-- Name: Users_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."Users_Id_seq"', 2, true);


--
-- TOC entry 4884 (class 2606 OID 16708)
-- Name: Favorites Favorites_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Favorites"
    ADD CONSTRAINT "Favorites_pkey" PRIMARY KEY ("Id");


--
-- TOC entry 4888 (class 2606 OID 16710)
-- Name: GameCards GameCards_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."GameCards"
    ADD CONSTRAINT "GameCards_pkey" PRIMARY KEY ("Id");


--
-- TOC entry 4890 (class 2606 OID 16712)
-- Name: GameRules GameRules_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."GameRules"
    ADD CONSTRAINT "GameRules_pkey" PRIMARY KEY ("Id");


--
-- TOC entry 4886 (class 2606 OID 16714)
-- Name: Favorites UX_Favorites_User_GameCard; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Favorites"
    ADD CONSTRAINT "UX_Favorites_User_GameCard" UNIQUE ("UserId", "GameCardId");


--
-- TOC entry 4894 (class 2606 OID 16716)
-- Name: Users Users_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Users"
    ADD CONSTRAINT "Users_pkey" PRIMARY KEY ("Id");


--
-- TOC entry 4891 (class 1259 OID 16717)
-- Name: UX_Users_Email_Lower; Type: INDEX; Schema: public; Owner: postgres
--

CREATE UNIQUE INDEX "UX_Users_Email_Lower" ON public."Users" USING btree (lower(("Email")::text));


--
-- TOC entry 4892 (class 1259 OID 16718)
-- Name: UX_Users_Login_Lower; Type: INDEX; Schema: public; Owner: postgres
--

CREATE UNIQUE INDEX "UX_Users_Login_Lower" ON public."Users" USING btree (lower(("Login")::text));


--
-- TOC entry 4895 (class 2606 OID 16719)
-- Name: Favorites Favorites_GameCardId_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Favorites"
    ADD CONSTRAINT "Favorites_GameCardId_fkey" FOREIGN KEY ("GameCardId") REFERENCES public."GameCards"("Id") ON DELETE CASCADE;


--
-- TOC entry 4896 (class 2606 OID 16724)
-- Name: Favorites Favorites_UserId_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Favorites"
    ADD CONSTRAINT "Favorites_UserId_fkey" FOREIGN KEY ("UserId") REFERENCES public."Users"("Id") ON DELETE CASCADE;


-- Completed on 2026-12-06 15:46:14

--
-- PostgreSQL database dump complete
--

