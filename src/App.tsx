import { useEffect, useMemo, useRef, useState, useCallback } from "react";

type Todo = {
  id: string;
  text: string;
  completed: boolean;
  createdAt: number;
};

type WeatherInfo = {
  city: string;
  temperature: number;
  humidity: number;
  windSpeed: number;
  weatherCode: number;
  aqi: number;
  condition: string;
  loaded: boolean;
  error: boolean;
};

type HotSearchTag = "SOCIAL" | "TECH" | "CITY" | "MEME";

type HotSearchItem = {
  id: string;
  tag: HotSearchTag;
  title: string;
  signal: number;
  url?: string;
};

type SystemQuote = {
  id: string;
  text: string;
};

type GeoLocation = {
  lat: number;
  lon: number;
  city: string;
};

const TODO_STORAGE_KEY = "cyber-life-terminal.todos";
const WEEKDAYS_CN = ["SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT"];
const GEO_STORAGE_KEY = "cyber-life-terminal.geo";
const DEFAULT_GEO: GeoLocation = { lat: 30.59, lon: 114.30, city: "WUHAN" };

const FALLBACK_HOT_SEARCH: Record<string, HotSearchItem[]> = {
  WEIBO: [
    { id: "wb-1", tag: "SOCIAL", title: "某顶流深夜发文引猜测 → 工作室三小时后紧急辟谣", signal: 98, url: "https://s.weibo.com/weibo?q=%E9%A1%B6%E6%B5%81%E6%B7%B1%E5%A4%9C%E5%8F%91%E6%96%87" },
    { id: "wb-2", tag: "SOCIAL", title: "内娱红毯造型大赏 → 网友辣评区已沦陷", signal: 95, url: "https://s.weibo.com/weibo?q=%E7%BA%A2%E6%AF%AF%E9%80%A0%E5%9E%8B" },
    { id: "wb-3", tag: "MEME", title: "打工人请假理由大赛 → 冠军：我家猫要考科目二", signal: 93, url: "https://s.weibo.com/weibo?q=%E6%89%93%E5%B7%A5%E4%BA%BA%E8%AF%B7%E5%81%87" },
    { id: "wb-4", tag: "CITY", title: "全国多地暴雨预警 → 通勤族上演水上漂", signal: 91, url: "https://s.weibo.com/weibo?q=%E6%9A%B4%E9%9B%A8%E9%A2%84%E8%AD%A6" },
    { id: "wb-5", tag: "TECH", title: "国产大模型新突破 → 参数量碾压GPT-4o", signal: 89, url: "https://s.weibo.com/weibo?q=%E5%9B%BD%E4%BA%A7%E5%A4%A7%E6%A8%A1%E5%9E%8B" },
    { id: "wb-6", tag: "SOCIAL", title: "年轻人开始流行Citywalk → 日均步数两万起", signal: 86, url: "https://s.weibo.com/weibo?q=Citywalk" },
    { id: "wb-7", tag: "MEME", title: "当代大学生期末状态 → 图书馆通宵区一座难求", signal: 84, url: "https://s.weibo.com/weibo?q=%E6%9C%9F%E6%9C%AB%E7%8A%B6%E6%80%81" },
    { id: "wb-8", tag: "CITY", title: "外卖配送费悄悄涨价 → 网友称已实现轻食自由反向版", signal: 81, url: "https://s.weibo.com/weibo?q=%E5%A4%96%E5%8D%96%E9%85%8D%E9%80%81%E8%B4%B9" },
    { id: "wb-9", tag: "TECH", title: "折叠屏手机价格跳水 → 二手市场出现踩踏式抛售", signal: 78, url: "https://s.weibo.com/weibo?q=%E6%8A%98%E5%8F%A0%E5%B1%8F%E6%89%8B%E6%9C%BA" },
    { id: "wb-10", tag: "SOCIAL", title: "相亲市场出现新赛道 → AI代聊服务月入过万", signal: 75, url: "https://s.weibo.com/weibo?q=AI%E4%BB%A3%E8%81%8A" },
  ],
  BILIBILI: [
    { id: "bili-1", tag: "TECH", title: "【硬核】用555定时器搓了一台能玩原神的电脑", signal: 99, url: "https://search.bilibili.com/all?keyword=555%E5%AE%9A%E6%97%B6%E5%99%A8%E7%94%B5%E8%84%91" },
    { id: "bili-2", tag: "MEME", title: "当老师发现全班都在用AI写作业 → 教室秒变法庭", signal: 97, url: "https://search.bilibili.com/all?keyword=AI%E5%86%99%E4%BD%9C%E4%B8%9A" },
    { id: "bili-3", tag: "MEME", title: "大学生军训才艺展示 → 教官看完沉默了整整三分钟", signal: 94, url: "https://search.bilibili.com/all?keyword=%E5%86%9B%E8%AE%AD%E6%89%8D%E8%89%BA" },
    { id: "bili-4", tag: "TECH", title: "实测：把ChatGPT塞进智能马桶 → 它居然开始写诗", signal: 92, url: "https://search.bilibili.com/all?keyword=ChatGPT%E6%99%BA%E8%83%BD%E9%A9%AC%E6%A1%B6" },
    { id: "bili-5", tag: "SOCIAL", title: "UP主探访凌晨四点的批发市场 → 比任何纪录片都真实", signal: 90, url: "https://search.bilibili.com/all?keyword=%E5%87%8C%E6%99%A8%E6%89%B9%E5%8F%91%E5%B8%82%E5%9C%BA" },
    { id: "bili-6", tag: "TECH", title: "花300块组装了一台能流畅运行Win11的主机 → 翻车实录", signal: 87, url: "https://search.bilibili.com/all?keyword=300%E5%9D%97%E7%BB%84%E8%A3%85%E6%9C%BA" },
    { id: "bili-7", tag: "MEME", title: "当室友发现你在偷偷学习 → 宿舍政治生态瞬间崩塌", signal: 85, url: "https://search.bilibili.com/all?keyword=%E5%AE%A4%E5%8F%8B%E5%81%B7%E5%81%B7%E5%AD%A6%E4%B9%A0" },
    { id: "bili-8", tag: "CITY", title: "日本便利店 vs 中国便利店终极对比 → 结果出乎意料", signal: 82, url: "https://search.bilibili.com/all?keyword=%E4%BE%BF%E5%88%A9%E5%BA%97%E5%AF%B9%E6%AF%94" },
    { id: "bili-9", tag: "SOCIAL", title: "跟拍外卖骑手一整天 → 最后那句话看哭了", signal: 79, url: "https://search.bilibili.com/all?keyword=%E8%B7%9F%E6%8B%8D%E5%A4%96%E5%8D%96%E9%AA%91%E6%89%8B" },
    { id: "bili-10", tag: "TECH", title: "用AI复原了100年前的老北京 → 网友：比横店真", signal: 76, url: "https://search.bilibili.com/all?keyword=AI%E5%A4%8D%E5%8E%9F%E8%80%81%E5%8C%97%E4%BA%AC" },
  ],
  DOUYIN: [
    { id: "dy-1", tag: "MEME", title: "全网都在跳的魔性舞蹈 → 原来出处是一个卖鱼大叔", signal: 99, url: "https://www.douyin.com/search/%E9%AD%94%E6%80%A7%E8%88%9E%E8%B9%88%E5%8D%96%E9%B1%BC%E5%A4%A7%E5%8F%94" },
    { id: "dy-2", tag: "SOCIAL", title: "00后整顿职场新操作 → 开会时掏出枕头当场午睡", signal: 96, url: "https://www.douyin.com/search/00%E5%90%8E%E6%95%B4%E9%A1%BF%E8%81%8C%E5%9C%BA" },
    { id: "dy-3", tag: "CITY", title: "路边摊炒饭大叔日入过万 → 网友：现在转行还来得及吗", signal: 93, url: "https://www.douyin.com/search/%E8%B7%AF%E8%BE%B9%E6%91%8A%E7%82%92%E9%A5%AD" },
    { id: "dy-4", tag: "MEME", title: "小学生作文《我的爸爸是程序员》 → 老师给了满分加鸡腿", signal: 91, url: "https://www.douyin.com/search/%E5%B0%8F%E5%AD%A6%E7%94%9F%E4%BD%9C%E6%96%87%E7%A8%8B%E5%BA%8F%E5%91%98" },
    { id: "dy-5", tag: "SOCIAL", title: "情侣吵架翻车现场 → 男方一个举动评论区集体倒戈", signal: 88, url: "https://www.douyin.com/search/%E6%83%85%E4%BE%A3%E5%90%B5%E6%9E%B6%E7%BF%BB%E8%BD%A6" },
    { id: "dy-6", tag: "MEME", title: "当代年轻人的冰箱 → 打开全是奶茶和昨天的外卖", signal: 86, url: "https://www.douyin.com/search/%E5%B9%B4%E8%BD%BB%E4%BA%BA%E5%86%B0%E7%AE%B1" },
    { id: "dy-7", tag: "CITY", title: "高铁上遇到的奇葩邻座 → 全程高能根本停不下来", signal: 83, url: "https://www.douyin.com/search/%E9%AB%98%E9%93%81%E5%A5%87%E8%91%A9%E9%82%BB%E5%BA%A7" },
    { id: "dy-8", tag: "TECH", title: "用AI把老板的照片变成二次元 → 他居然当了头像", signal: 80, url: "https://www.douyin.com/search/AI%E8%80%81%E6%9D%BF%E4%BA%8C%E6%AC%A1%E5%85%83" },
    { id: "dy-9", tag: "SOCIAL", title: "相亲对象带了八个朋友 → 男方看到账单后表情管理失败", signal: 77, url: "https://www.douyin.com/search/%E7%9B%B8%E4%BA%B2%E5%B8%A6%E5%85%AB%E4%B8%AA%E6%9C%8B%E5%8F%8B" },
    { id: "dy-10", tag: "MEME", title: "社恐人的外卖备注 → 写了200字小作文就为了不打电话", signal: 74, url: "https://www.douyin.com/search/%E7%A4%BE%E6%81%90%E5%A4%96%E5%8D%96%E5%A4%87%E6%B3%A8" },
  ],
  XHS: [
    { id: "xhs-1", tag: "SOCIAL", title: "裸辞后gap year第一站 → 大理的数字游民社区太香了", signal: 98, url: "https://www.xiaohongshu.com/search_result?keyword=%E8%A3%B8%E8%BE%9E%E5%A4%A7%E7%90%86%E6%95%B0%E5%AD%97%E6%B8%B8%E6%B0%91" },
    { id: "xhs-2", tag: "CITY", title: "上海武康路探店实录 → 这家咖啡馆的拿铁会变色", signal: 95, url: "https://www.xiaohongshu.com/search_result?keyword=%E6%AD%A6%E5%BA%B7%E8%B7%AF%E5%92%96%E5%95%A1" },
    { id: "xhs-3", tag: "SOCIAL", title: "i人 vs e人周末对比 → 评论区吵了三千楼", signal: 92, url: "https://www.xiaohongshu.com/search_result?keyword=i%E4%BA%BAe%E4%BA%BA%E5%91%A8%E6%9C%AB" },
    { id: "xhs-4", tag: "MEME", title: "租房改造前后对比 → 房东看完想涨房租", signal: 90, url: "https://www.xiaohongshu.com/search_result?keyword=%E7%A7%9F%E6%88%BF%E6%94%B9%E9%80%A0" },
    { id: "xhs-5", tag: "CITY", title: "成都太古里街拍合集 → 路人的穿搭比明星还绝", signal: 87, url: "https://www.xiaohongshu.com/search_result?keyword=%E6%88%90%E9%83%BD%E5%A4%AA%E5%8F%A4%E9%87%8C%E8%A1%97%E6%8B%8D" },
    { id: "xhs-6", tag: "SOCIAL", title: "985毕业去摆摊 → 日营业额让我重新理解了知识的力量", signal: 84, url: "https://www.xiaohongshu.com/search_result?keyword=985%E6%AF%95%E4%B8%9A%E6%91%86%E6%91%8A" },
    { id: "xhs-7", tag: "MEME", title: "打工人的工位进化史 → 从极简主义到赛博仓库", signal: 82, url: "https://www.xiaohongshu.com/search_result?keyword=%E6%89%93%E5%B7%A5%E4%BA%BA%E5%B7%A5%E4%BD%8D" },
    { id: "xhs-8", tag: "CITY", title: "长沙夜生活攻略 → 这条街凌晨三点还在排队", signal: 79, url: "https://www.xiaohongshu.com/search_result?keyword=%E9%95%BF%E6%B2%99%E5%A4%9C%E7%94%9F%E6%B4%BB" },
    { id: "xhs-9", tag: "TECH", title: "用iPad当生产力工具一年 → 它最终变成了泡面盖", signal: 76, url: "https://www.xiaohongshu.com/search_result?keyword=iPad%E7%94%9F%E4%BA%A7%E5%8A%9B" },
    { id: "xhs-10", tag: "SOCIAL", title: "月薪三千的精致生活指南 → 评论区全是借钱的", signal: 73, url: "https://www.xiaohongshu.com/search_result?keyword=%E6%9C%88%E8%96%AA%E4%B8%89%E5%8D%83%E7%B2%BE%E8%87%B4" },
  ],
};

const API_SOURCES = [
  { name: "WEIBO", url: "/api/hotlist/wbHot", searchBase: "https://s.weibo.com/weibo?q=", searchUrl: "https://s.weibo.com/weibo?q=" },
  { name: "BILIBILI", url: "/api/hotlist/bili", searchBase: "https://search.bilibili.com/all?keyword=", searchUrl: "https://search.bilibili.com/all?keyword=" },
  { name: "DOUYIN", url: "/api/hotlist/douyinHot", searchBase: "https://www.douyin.com/search/", searchUrl: "https://www.douyin.com/search/" },
  { name: "XHS", url: "/api/hotlist/xhsHot", searchBase: "https://www.xiaohongshu.com/search_result?keyword=", searchUrl: "https://www.xiaohongshu.com/search_result?keyword=" },
];

const SEARCH_PLATFORMS = [
  { name: "微博", key: "weibo", url: (q: string) => `https://s.weibo.com/weibo?q=${encodeURIComponent(q)}` },
  { name: "哔哩哔哩", key: "bilibili", url: (q: string) => `https://search.bilibili.com/all?keyword=${encodeURIComponent(q)}` },
  { name: "抖音", key: "douyin", url: (q: string) => `https://www.douyin.com/search/${encodeURIComponent(q)}` },
  { name: "小红书", key: "xiaohongshu", url: (q: string) => `https://www.xiaohongshu.com/search_result?keyword=${encodeURIComponent(q)}` },
];

function openNewWindow(url: string) {
  window.open(url, "_blank", "width=1200,height=800,noopener,noreferrer");
}

function classifyTag(title: string): HotSearchTag {
  if (/[Aa][Ii]|手机|芯片|科技|互联网|算法|机器人|量子|5[Gg]|6[Gg]|华为|苹果|iPhone|特斯拉|SpaceX|大模型|GPU|编程|代码|软件|硬件|发布/.test(title)) return "TECH";
  if (/地铁|公交|交通|天气|房价|租房|便利店|外卖|快递|高铁|机场|堵车|延误|涨价|降价|超市|医院|学校|地铁/.test(title)) return "CITY";
  if (/猫|狗|搞笑|沙雕|离谱|笑死|打工人|摸鱼|摆烂|躺平|内卷|破防|emo|显眼包/.test(title)) return "MEME";
  return "SOCIAL";
}

async function tryFetch(url: string): Promise<unknown | null> {
  try {
    const res = await fetch(url, { signal: AbortSignal.timeout(6000) });
    if (!res.ok) return null;
    const data = await res.json();
    if (data && typeof data === "object") return data;
  } catch { /* ignore */ }
  return null;
}

function extractItems(data: unknown): { title: string; url?: string }[] | null {
  if (!data || typeof data !== "object") return null;
  const d = data as Record<string, unknown>;

  function pickUrl(obj: Record<string, unknown>): string | undefined {
    return (obj.url || obj.link || obj.mobileUrl || obj.href) as string | undefined;
  }

  function normalize(arr: unknown): { title: string; url?: string }[] | null {
    if (!Array.isArray(arr) || arr.length === 0) return null;
    const first = arr[0];
    if (typeof first === "object" && first !== null && "title" in (first as Record<string, unknown>)) {
      return (arr as Record<string, unknown>[]).map((item) => ({ title: String(item.title), url: pickUrl(item) }));
    }
    if (typeof first === "string") return (arr as string[]).map((t) => ({ title: t }));
    return null;
  }

  return normalize(d.data) || normalize(d.list) || normalize(d.result) || normalize(d) || null;
}

const PLATFORM_LABELS: Record<string, string> = {
  WEIBO: "微博热搜",
  BILIBILI: "哔哩哔哩热门",
  DOUYIN: "抖音热榜",
  XHS: "小红书发现",
};

const PLATFORM_COLORS: Record<string, string> = {
  WEIBO: "#ff00ff",
  BILIBILI: "#00ffff",
  DOUYIN: "#39ff14",
  XHS: "#ff4444",
};

async function fetchFromOneSource(srcIndex: number): Promise<{ items: HotSearchItem[]; source: string }> {
  const src = API_SOURCES[srcIndex % API_SOURCES.length];
  const data = await tryFetch(src.url);
  if (data) {
    const raw = extractItems(data);
    if (raw && raw.length > 0) {
      const items = raw.slice(0, 10).map((item, i) => ({
        id: `${src.name.toLowerCase()}-${i}-${Date.now()}`,
        tag: classifyTag(item.title),
        title: item.title,
        signal: Math.min(99, Math.max(55, 99 - i * 4 + Math.floor(Math.random() * 6) - 3)),
        url: item.url || `${src.searchBase}${encodeURIComponent(item.title)}`,
      }));
      return { items, source: src.name };
    }
  }
  const pool = FALLBACK_HOT_SEARCH[src.name] ?? FALLBACK_HOT_SEARCH.WEIBO;
  const shuffled = [...pool].sort(() => Math.random() - 0.5).slice(0, 10).map((item) => ({
    ...item,
    signal: Math.min(99, Math.max(55, item.signal + Math.floor(Math.random() * 11) - 5)),
  }));
  return { items: shuffled, source: src.name };
}

const systemQuotes: SystemQuote[] = [
  { id: "q-001", text: "城市不会睡着，只会把疲惫切换成夜间模式。" },
  { id: "q-002", text: "生活建议：如果任务无法完成，先确认自己是否已经充电。" },
  { id: "q-003", text: "伪新闻快讯：本地咖啡因指数突破警戒线，办公室仍保持表面平静。" },
  { id: "q-004", text: "赛博名言：别和红灯赛跑，它背后有整个交通系统撑腰。" },
  { id: "q-005", text: "街头广播：今日适合低调生存，高亮完成一个小目标。" },
  { id: "q-006", text: "系统提示：记忆体已不足，建议删除本日焦虑缓存。" },
  { id: "q-007", text: "城市情报：午夜便利店仍为人类保留温暖补丁。" },
];

const bootLines = [
  { text: "> INITIALIZING NETWATCH TERMINAL v2.077...", delay: 0 },
  { text: "> LOADING NEURAL INTERFACE DRIVERS...", delay: 300 },
  { text: "> CONNECTING TO CITY GRID [NEO-SHANGHAI L3]...", delay: 700 },
  { text: "> SIGNAL LOCK ACQUIRED // STRENGTH 94%", delay: 1100 },
  { text: "> HOT_SEARCH: VITE PROXY → vvhan.com // REAL-TIME", delay: 1500 },
  { text: "> WEATHER NODE: OPEN-METEO API CONNECTED", delay: 1800 },
  { text: "> TODO QUEUE: LOCAL_STORAGE MOUNTED", delay: 2100 },
  { text: "> ALL SYSTEMS NOMINAL. WELCOME, CITIZEN.", delay: 2500 },
];

const alertMessages = [
  "INTRUSION ATTEMPT BLOCKED // PORT 8080",
  "MEMORY DEFRAGMENTED // +12MB RECLAIMED",
  "CITY GRID PING: 12ms // NOMINAL",
  "NEW GOSSIP DETECTED // PROCESSING...",
  "CAFFEINE LEVEL: CRITICAL // REFILL RECOMMENDED",
  "BACKGROUND TASK COMPLETE: anxiety.exe",
  "NETWORK LATENCY: 3ms // SUBOPTIMAL",
];

function pad(value: number) {
  return String(value).padStart(2, "0");
}

function toHex(value: number) {
  return value.toString(16).toUpperCase().padStart(2, "0");
}

function formatTime(date: Date) {
  return `${pad(date.getHours())}:${pad(date.getMinutes())}:${pad(date.getSeconds())}`;
}

function formatHexTime(date: Date) {
  return `${toHex(date.getHours())}:${toHex(date.getMinutes())}:${toHex(date.getSeconds())}`;
}

function formatDate(date: Date) {
  return `${date.getFullYear()}.${pad(date.getMonth() + 1)}.${pad(date.getDate())}`;
}

function getCountdown(targetHour = 18, targetMinute = 0) {
  const now = new Date();
  const target = new Date();
  target.setHours(targetHour, targetMinute, 0, 0);
  if (target.getTime() < now.getTime()) target.setDate(target.getDate() + 1);
  const diff = target.getTime() - now.getTime();
  return `${pad(Math.floor(diff / 3600000))}:${pad(Math.floor((diff / 60000) % 60))}:${pad(Math.floor((diff / 1000) % 60))}`;
}

/* ── MATRIX RAIN CANVAS ── */
function MatrixRain() {
  const canvasRef = useRef<HTMLCanvasElement>(null);

  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;
    const ctx = canvas.getContext("2d");
    if (!ctx) return;

    const chars = "01アイウエオカキクケコサシスセソタチツテトナニヌネノ".split("");
    let w = 0, h = 0, columns = 0, drops: number[] = [];

    const resize = () => {
      w = canvas.width = window.innerWidth;
      h = canvas.height = window.innerHeight;
      columns = Math.floor(w / 20);
      drops = Array.from({ length: columns }, () => Math.random() * -80);
    };
    resize();
    window.addEventListener("resize", resize);

    const draw = () => {
      ctx.fillStyle = "rgba(2, 3, 6, 0.06)";
      ctx.fillRect(0, 0, w, h);
      ctx.font = "13px monospace";

      for (let i = 0; i < columns; i++) {
        const char = chars[Math.floor(Math.random() * chars.length)];
        const x = i * 20;
        const y = drops[i] * 20;
        const r = Math.random();
        ctx.fillStyle = r < 0.04 ? "rgba(0, 255, 255, 0.35)" : r < 0.08 ? "rgba(255, 0, 255, 0.2)" : "rgba(57, 255, 20, 0.08)";
        ctx.fillText(char, x, y);
        if (y > h && Math.random() > 0.988) drops[i] = 0;
        drops[i] += 0.35 + Math.random() * 0.25;
      }
    };

    const timer = window.setInterval(draw, 55);
    return () => { window.clearInterval(timer); window.removeEventListener("resize", resize); };
  }, []);

  return <canvas ref={canvasRef} className="matrix-canvas" />;
}

/* ── BOOT SEQUENCE ── */
function BootSequence({ onComplete }: { onComplete: () => void }) {
  const [lines, setLines] = useState<string[]>([]);
  const [done, setDone] = useState(false);

  useEffect(() => {
    const timers: number[] = [];
    bootLines.forEach((line) => {
      timers.push(window.setTimeout(() => setLines((prev) => [...prev, line.text]), line.delay));
    });
    timers.push(window.setTimeout(() => setDone(true), 2900));
    timers.push(window.setTimeout(onComplete, 3400));
    return () => timers.forEach(window.clearTimeout);
  }, [onComplete]);

  return (
    <div className={`boot-screen ${done ? "boot-fade" : ""}`}>
      <div className="boot-brand">NΞT</div>
      <div className="boot-lines">
        {lines.map((line, i) => (
          <p key={i} className="boot-line">{line}</p>
        ))}
      </div>
      <div className="boot-bar">
        <div className="boot-bar-fill" />
      </div>
    </div>
  );
}

/* ── SYSTEM HEALTH MONITOR ── */
function SystemHealth() {
  const [cpu, setCpu] = useState(42);
  const [mem, setMem] = useState(61);
  const [net, setNet] = useState(28);

  useEffect(() => {
    const t = window.setInterval(() => {
      setCpu((v) => Math.min(99, Math.max(15, v + Math.floor(Math.random() * 11) - 5)));
      setMem((v) => Math.min(95, Math.max(40, v + Math.floor(Math.random() * 7) - 3)));
      setNet((v) => Math.min(99, Math.max(5, v + Math.floor(Math.random() * 15) - 7)));
    }, 2000);
    return () => window.clearInterval(t);
  }, []);

  const barColor = (v: number) => (v > 80 ? "bar-hot" : v > 50 ? "bar-warm" : "bar-cool");

  return (
    <div className="sys-health">
      <div className="sys-health-item">
        <span>CPU</span>
        <div className="sys-bar-track"><div className={`sys-bar-fill ${barColor(cpu)}`} style={{ width: `${cpu}%` }} /></div>
        <i>{cpu}%</i>
      </div>
      <div className="sys-health-item">
        <span>MEM</span>
        <div className="sys-bar-track"><div className={`sys-bar-fill ${barColor(mem)}`} style={{ width: `${mem}%` }} /></div>
        <i>{mem}%</i>
      </div>
      <div className="sys-health-item">
        <span>NET</span>
        <div className="sys-bar-track"><div className={`sys-bar-fill ${barColor(net)}`} style={{ width: `${net}%` }} /></div>
        <i>{net}%</i>
      </div>
    </div>
  );
}

/* ── WAVEFORM VISUALIZER ── */
function Waveform() {
  const canvasRef = useRef<HTMLCanvasElement>(null);

  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;
    const ctx = canvas.getContext("2d");
    if (!ctx) return;

    canvas.width = 280;
    canvas.height = 36;
    let phase = 0;

    const draw = () => {
      ctx.clearRect(0, 0, 280, 36);
      ctx.beginPath();
      ctx.strokeStyle = "rgba(0, 255, 255, 0.5)";
      ctx.lineWidth = 1.5;

      for (let x = 0; x < 280; x++) {
        const y = 18 + Math.sin(x * 0.04 + phase) * 8 + Math.sin(x * 0.02 + phase * 0.7) * 5 + (Math.random() - 0.5) * 2;
        x === 0 ? ctx.moveTo(x, y) : ctx.lineTo(x, y);
      }
      ctx.stroke();

      ctx.beginPath();
      ctx.strokeStyle = "rgba(255, 0, 255, 0.3)";
      ctx.lineWidth = 1;
      for (let x = 0; x < 280; x++) {
        const y = 18 + Math.sin(x * 0.03 + phase * 1.3) * 6 + Math.cos(x * 0.05 + phase * 0.5) * 4;
        x === 0 ? ctx.moveTo(x, y) : ctx.lineTo(x, y);
      }
      ctx.stroke();
      phase += 0.08;
    };

    const timer = window.setInterval(draw, 50);
    return () => window.clearInterval(timer);
  }, []);

  return <canvas ref={canvasRef} className="waveform-canvas" />;
}

/* ── RANDOM ALERT POPUP ── */
function AlertPopup() {
  const [alert, setAlert] = useState<string | null>(null);
  const [visible, setVisibility] = useState(false);

  useEffect(() => {
    const show = () => {
      const msg = alertMessages[Math.floor(Math.random() * alertMessages.length)];
      setAlert(msg);
      setVisibility(true);
      window.setTimeout(() => setVisibility(false), 3500);
    };
    show();
    const t = window.setInterval(show, 15000 + Math.random() * 10000);
    return () => window.clearInterval(t);
  }, []);

  if (!alert) return null;

  return (
    <div className={`alert-popup ${visible ? "alert-show" : "alert-hide"}`}>
      <span className="alert-icon">!</span>
      <p>{alert}</p>
    </div>
  );
}

/* ── STATUS BAR ── */
function StatusBar() {
  const [now, setNow] = useState(new Date());
  useEffect(() => { const t = window.setInterval(() => setNow(new Date()), 1000); return () => window.clearInterval(t); }, []);

  return (
    <header className="status-shell">
      <div className="brand-block">
        <span className="brand-mark">NΞT</span>
        <div>
          <p>PUBLIC LIFE TERMINAL</p>
          <strong>STREET NODE 07</strong>
        </div>
      </div>
      <div className="status-grid">
        <div className="status-tile cyan">
          <span>SYS TIME</span>
          <strong>{formatTime(now)}</strong>
          <em>{formatHexTime(now)}</em>
        </div>
        <div className="status-tile pink">
          <span>DATE</span>
          <strong>{formatDate(now)} {WEEKDAYS_CN[now.getDay()]}</strong>
        </div>
        <div className="status-tile green">
          <span>OFFLINE IN</span>
          <strong>{getCountdown(18, 0)}</strong>
        </div>
      </div>
    </header>
  );
}

/* ── TODO PANEL ── */
function TodoPanel() {
  const [todos, setTodos] = useState<Todo[]>(() => {
    try {
      const saved = window.localStorage.getItem(TODO_STORAGE_KEY);
      if (saved) return JSON.parse(saved) as Todo[];
    } catch { return []; }
    return [
      { id: crypto.randomUUID(), text: "补充咖啡因", completed: false, createdAt: Date.now() },
      { id: crypto.randomUUID(), text: "清空今日小型任务队列", completed: false, createdAt: Date.now() },
    ];
  });
  const [input, setInput] = useState("");
  const [editingId, setEditingId] = useState<string | null>(null);
  const [editingText, setEditingText] = useState("");

  useEffect(() => { window.localStorage.setItem(TODO_STORAGE_KEY, JSON.stringify(todos)); }, [todos]);
  const activeCount = todos.filter((t) => !t.completed).length;
  const addTodo = () => { const text = input.trim(); if (!text) return; setTodos((c) => [{ id: crypto.randomUUID(), text, completed: false, createdAt: Date.now() }, ...c]); setInput(""); };
  const removeTodo = (id: string) => setTodos((c) => c.filter((t) => t.id !== id));
  const toggleTodo = (id: string) => setTodos((c) => c.map((t) => (t.id === id ? { ...t, completed: !t.completed } : t)));
  const startEditing = (t: Todo) => { setEditingId(t.id); setEditingText(t.text); };
  const saveEditing = () => { const text = editingText.trim(); if (!editingId || !text) return; setTodos((c) => c.map((t) => (t.id === editingId ? { ...t, text } : t))); setEditingId(null); setEditingText(""); };

  return (
    <div className="terminal-frame">
      <div className="section-header">
        <div><p className="section-code">LIFE_INTEL / A-01</p><h2>今日待办队列</h2></div>
        <span>{activeCount} ACTIVE</span>
      </div>
      <div className="command-line">
        <span>RUN</span>
        <input value={input} onChange={(e) => setInput(e.target.value)} onKeyDown={(e) => e.key === "Enter" && addTodo()} placeholder="add --task='输入新的生活任务'" />
        <button onClick={addTodo}>EXEC</button>
      </div>
      <div className="todo-stack">
        {todos.map((todo, i) => (
          <div className={todo.completed ? "todo-row done" : "todo-row"} key={todo.id}>
            <button className="todo-index" onClick={() => toggleTodo(todo.id)}>{todo.completed ? "OK" : pad(i + 1)}</button>
            {editingId === todo.id ? (
              <input className="todo-edit" value={editingText} onChange={(e) => setEditingText(e.target.value)} onKeyDown={(e) => { if (e.key === "Enter") saveEditing(); if (e.key === "Escape") setEditingId(null); }} autoFocus />
            ) : (
              <button className="todo-text" onDoubleClick={() => startEditing(todo)}>{todo.text}</button>
            )}
            <div className="todo-actions">
              {editingId === todo.id ? <button onClick={saveEditing}>SAVE</button> : <button onClick={() => startEditing(todo)}>EDIT</button>}
              <button onClick={() => removeTodo(todo.id)}>DROP</button>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}

/* ── WEATHER API ── */
const WMO_CODE_MAP: Record<number, string> = {
  0: "晴空 // CLEAR SKY",
  1: "大部晴朗 // MAINLY CLEAR",
  2: "局部多云 // PARTLY CLOUDY",
  3: "阴天 // OVERCAST",
  45: "雾 // FOG",
  48: "霜雾 // DEPOSITING RIME FOG",
  51: "小毛毛雨 // LIGHT DRIZZLE",
  53: "中毛毛雨 // MODERATE DRIZZLE",
  55: "大毛毛雨 // DENSE DRIZZLE",
  56: "冻毛毛雨 // LIGHT FREEZING DRIZZLE",
  57: "重冻毛毛雨 // DENSE FREEZING DRIZZLE",
  61: "小雨 // SLIGHT RAIN",
  63: "中雨 // MODERATE RAIN",
  65: "大雨 // HEAVY RAIN",
  66: "冻小雨 // LIGHT FREEZING RAIN",
  67: "冻大雨 // HEAVY FREEZING RAIN",
  71: "小雪 // SLIGHT SNOW",
  73: "中雪 // MODERATE SNOW",
  75: "大雪 // HEAVY SNOW",
  77: "雪粒 // SNOW GRAINS",
  80: "小阵雨 // SLIGHT RAIN SHOWERS",
  81: "中阵雨 // MODERATE RAIN SHOWERS",
  82: "大阵雨 // VIOLENT RAIN SHOWERS",
  85: "小阵雪 // SLIGHT SNOW SHOWERS",
  86: "大阵雪 // HEAVY SNOW SHOWERS",
  95: "雷暴 // THUNDERSTORM",
  96: "雷暴伴小冰雹 // THUNDERSTORM WITH HAIL",
  99: "雷暴伴大冰雹 // THUNDERSTORM WITH HEAVY HAIL",
};

function getConditionText(code: number): string {
  return WMO_CODE_MAP[code] ?? `未知信号 // CODE ${code}`;
}

function getAqiLevel(aqi: number): string {
  if (aqi <= 50) return "优 // EXCELLENT";
  if (aqi <= 100) return "良 // GOOD";
  if (aqi <= 150) return "轻度污染 // SENSITIVE";
  if (aqi <= 200) return "中度污染 // UNHEALTHY";
  if (aqi <= 300) return "重度污染 // VERY UNHEALTHY";
  return "严重污染 // HAZARDOUS";
}

function getStoredGeo(): GeoLocation {
  try {
    const saved = window.localStorage.getItem(GEO_STORAGE_KEY);
    if (saved) return JSON.parse(saved) as GeoLocation;
  } catch { /* ignore */ }
  return DEFAULT_GEO;
}

function useGeoLocation() {
  const [geo, setGeo] = useState<GeoLocation>(getStoredGeo);
  const [locating, setLocating] = useState(false);

  const detect = useCallback(() => {
    if (!navigator.geolocation) return;
    setLocating(true);
    navigator.geolocation.getCurrentPosition(
      async (pos) => {
        const { latitude: lat, longitude: lon } = pos.coords;
        let city = `${lat.toFixed(2)}N ${lon.toFixed(2)}E`;
        try {
          const res = await fetch(`https://geocoding-api.open-meteo.com/v1/search?name=&latitude=${lat}&longitude=${lon}&count=1&language=zh`);
          const data = await res.json();
          if (data.results?.[0]?.name) city = data.results[0].name;
        } catch { /* use coords as city name */ }
        const newGeo = { lat: Math.round(lat * 100) / 100, lon: Math.round(lon * 100) / 100, city: city.toUpperCase() };
        setGeo(newGeo);
        window.localStorage.setItem(GEO_STORAGE_KEY, JSON.stringify(newGeo));
        setLocating(false);
      },
      () => setLocating(false),
      { enableHighAccuracy: false, timeout: 8000, maximumAge: 600000 },
    );
  }, []);

  return { geo, locating, detect };
}

async function fetchWeather(lat: number, lon: number, city: string): Promise<WeatherInfo> {
  const weatherUrl = `https://api.open-meteo.com/v1/forecast?latitude=${lat}&longitude=${lon}&current=temperature_2m,relative_humidity_2m,weather_code,wind_speed_10m&timezone=Asia/Shanghai`;
  const aqiUrl = `https://air-quality-api.open-meteo.com/v1/air-quality?latitude=${lat}&longitude=${lon}&current=us_aqi&timezone=Asia/Shanghai`;

  const [weatherRes, aqiRes] = await Promise.all([fetch(weatherUrl), fetch(aqiUrl)]);
  const weatherData = await weatherRes.json();
  const aqiData = await aqiRes.json();

  const current = weatherData.current;
  const aqi = aqiData.current?.us_aqi ?? 0;

  return {
    city,
    temperature: Math.round(current.temperature_2m),
    humidity: current.relative_humidity_2m,
    windSpeed: current.wind_speed_10m,
    weatherCode: current.weather_code,
    aqi,
    condition: getConditionText(current.weather_code),
    loaded: true,
    error: false,
  };
}

/* ── WEATHER PANEL ── */
function WeatherPanel() {
  const { geo, locating, detect } = useGeoLocation();
  const [weather, setWeather] = useState<WeatherInfo>({
    city: geo.city,
    temperature: 0,
    humidity: 0,
    windSpeed: 0,
    weatherCode: 0,
    aqi: 0,
    condition: "正在连接气象节点...",
    loaded: false,
    error: false,
  });

  const load = useCallback(async () => {
    try {
      const data = await fetchWeather(geo.lat, geo.lon, geo.city);
      setWeather(data);
    } catch {
      setWeather((w) => ({ ...w, error: true, condition: "信号丢失 // CONNECTION FAILED", loaded: false }));
    }
  }, [geo]);

  useEffect(() => {
    load();
    const t = window.setInterval(load, 600000);
    return () => window.clearInterval(t);
  }, [load]);

  const condColor = weather.weatherCode >= 61 ? "text-[#00ffff]" : weather.weatherCode >= 45 ? "text-[#ff00ff]" : "text-[#39ff14]";

  return (
    <div className="terminal-frame">
      <div className="section-header">
        <div><p className="section-code">ENV_NODE / B-14</p><h2>天气信号</h2></div>
        <div className="flex items-center gap-2">
          <span>{weather.loaded ? "LIVE" : weather.error ? "ERR" : "..."}</span>
          <button className="geo-btn" onClick={detect} disabled={locating} title="自动定位">
            {locating ? "定位中..." : "定位"}
          </button>
        </div>
      </div>
      <div className="weather-display">
        <div className="temperature-block">
          <strong>{weather.loaded ? `${weather.temperature}°` : "--"}</strong>
          <span>C</span>
        </div>
        <div className="weather-copy">
          <p>{weather.city} / {geo.lat.toFixed(2)}N {geo.lon.toFixed(2)}E</p>
          <h3 className={condColor}>{weather.condition}</h3>
          <span>
            {weather.loaded
              ? `HUM ${weather.humidity}% // WIND ${weather.windSpeed} km/h // AQI ${weather.aqi} ${getAqiLevel(weather.aqi)}`
              : "正在查询气象数据..."}
          </span>
        </div>
      </div>
      <div className="api-slot">
        {weather.loaded
          ? `LAST SYNC: ${new Date().toLocaleTimeString("zh-CN")} // SOURCE: OPEN-METEO // NEXT SYNC 10MIN`
          : weather.error
            ? "RETRYING... // CHECK NETWORK"
            : "CONNECTING TO API..."}
      </div>
    </div>
  );
}

/* ── SEARCH BAR ── */
function SearchBar() {
  const [query, setQuery] = useState("");
  const [platformIndex, setPlatformIndex] = useState(0);
  const platform = SEARCH_PLATFORMS[platformIndex];

  const handleSearch = () => {
    if (!query.trim()) return;
    openNewWindow(platform.url(query.trim()));
  };

  return (
    <div className="search-bar">
      <div className="search-platforms">
        {SEARCH_PLATFORMS.map((p, i) => (
          <button
            key={p.key}
            className={i === platformIndex ? "search-plat active" : "search-plat"}
            onClick={() => setPlatformIndex(i)}
          >
            {p.name}
          </button>
        ))}
      </div>
      <div className="search-input-row">
        <span className="search-prefix">SEARCH &gt;</span>
        <input
          className="search-input"
          value={query}
          onChange={(e) => setQuery(e.target.value)}
          onKeyDown={(e) => e.key === "Enter" && handleSearch()}
          placeholder={`在${platform.name}搜索...`}
        />
        <button className="search-go" onClick={handleSearch}>GO</button>
      </div>
    </div>
  );
}

/* ── HOT SEARCH FEED ── */
function HotSearchFeed() {
  const [items, setItems] = useState<HotSearchItem[]>(FALLBACK_HOT_SEARCH.WEIBO);
  const [source, setSource] = useState("WEIBO");
  const [loading, setLoading] = useState(true);
  const [refreshKey, setRefreshKey] = useState(0);
  const sourceRef = useRef(0);

  const load = useCallback(async () => {
    setLoading(true);
    const idx = sourceRef.current;
    sourceRef.current = (idx + 1) % API_SOURCES.length;
    const result = await fetchFromOneSource(idx);
    setItems(result.items);
    setSource(result.source);
    setLoading(false);
  }, []);

  useEffect(() => {
    load();
    const t = window.setInterval(() => {
      load();
      setRefreshKey((k) => k + 1);
    }, 10000);
    return () => window.clearInterval(t);
  }, [load]);

  const tagColor: Record<HotSearchTag, string> = { SOCIAL: "tag-social", TECH: "tag-tech", CITY: "tag-city", MEME: "tag-meme" };
  const signalClass = (v: number) => (v >= 90 ? "signal-high" : v >= 75 ? "signal-mid" : "signal-low");
  const platLabel = PLATFORM_LABELS[source] ?? source;
  const platColor = PLATFORM_COLORS[source] ?? "#00ffff";

  return (
    <section className="feed-panel" key={refreshKey}>
      <div className="feed-topline">
        <div>
          <div className="feed-source-row">
            <span className="feed-source-dot" style={{ background: platColor, boxShadow: `0 0 8px ${platColor}` }} />
            <span className="feed-source-name" style={{ color: platColor }}>{platLabel}</span>
            <span className="feed-source-tag">AUTO ROTATE 10S</span>
          </div>
          <h1 className="glitch-title" data-text="当前热搜情报流">当前热搜情报流</h1>
        </div>
        <div className="radar-badge"><span />{loading ? "SYNCING..." : "LIVE"}</div>
      </div>
      <div className="feed-platform-bar">
        {API_SOURCES.map((s) => (
          <span key={s.name} className={s.name === source ? "plat-chip active" : "plat-chip"} style={s.name === source ? { borderColor: platColor, color: platColor, boxShadow: `0 0 6px ${platColor}40` } : {}}>
            {PLATFORM_LABELS[s.name] ?? s.name}
          </span>
        ))}
      </div>
      {items.length > 0 && (
        <a className="feed-hero" onClick={() => openNewWindow(items[0]?.url ?? "")} role="button" tabIndex={0}>
          <span style={{ color: platColor }}>PRIORITY SIGNAL // {source}</span>
          <strong>{items[0]?.signal ?? 0}%</strong>
          <p>{items[0]?.title}</p>
        </a>
      )}
      <div className="feed-list">
        {items.map((item, index) => (
          <a onClick={() => openNewWindow(item.url ?? "")} role="button" tabIndex={0} className="feed-item" key={`${item.id}-${index}`}>
            <div className="feed-rank" style={index === 0 ? { color: platColor, borderColor: `${platColor}40` } : {}}>{pad(index + 1)}</div>
            <div className="feed-content">
              <div className="feed-meta">
                <span className={tagColor[item.tag]}>[{item.tag}]</span>
                <div className="signal-bar-wrap">
                  <div className={`signal-bar ${signalClass(item.signal)}`} style={{ width: `${item.signal}%` }} />
                  <i>{item.signal}%</i>
                </div>
              </div>
              <span className="feed-link">{item.title}</span>
            </div>
          </a>
        ))}
      </div>
      <div className="ticker">
        <div>BROADCAST // SOURCE: {platLabel} // NEXT SWITCH 10S // CLICK TO OPEN ON {source} //</div>
      </div>
    </section>
  );
}

/* ── FOOTER LOG ── */
function FooterLog() {
  const [quoteIndex, setQuoteIndex] = useState(() => Math.floor(Math.random() * systemQuotes.length));
  const [visibleText, setVisibleText] = useState("");
  const quote = useMemo(() => systemQuotes[quoteIndex], [quoteIndex]);

  useEffect(() => {
    setVisibleText("");
    let i = 0;
    const typing = window.setInterval(() => { i += 1; setVisibleText(quote.text.slice(0, i)); if (i >= quote.text.length) window.clearInterval(typing); }, 38);
    const next = window.setTimeout(() => setQuoteIndex((c) => (c + 1) % systemQuotes.length), 9500);
    return () => { window.clearInterval(typing); window.clearTimeout(next); };
  }, [quote]);

  return (
    <footer className="footer-log">
      <span>SYS_MESSAGE</span>
      <p>{visibleText}<b>▋</b></p>
    </footer>
  );
}

/* ── APP ── */
export default function App() {
  const [booted, setBooted] = useState(false);
  const onBoot = useCallback(() => setBooted(true), []);

  return (
    <>
      {!booted && <BootSequence onComplete={onBoot} />}
      <main className={`terminal-world ${booted ? "world-active" : "world-hidden"}`}>
        <MatrixRain />
        <div className="city-glow" />
        <div className="terminal-shell">
          <StatusBar />
          <SystemHealth />
          <SearchBar />
          <section className="main-grid">
            <aside className="side-column">
              <TodoPanel />
              <WeatherPanel />
              <div className="terminal-frame waveform-frame">
                <div className="section-header">
                  <div><p className="section-code">SIGNAL / C-07</p><h2>数据波形</h2></div>
                  <span>LIVE</span>
                </div>
                <Waveform />
              </div>
            </aside>
            <HotSearchFeed />
          </section>
          <FooterLog />
        </div>
        <AlertPopup />
      </main>
    </>
  );
}
