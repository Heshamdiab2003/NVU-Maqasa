import { useState } from "react";
import { SignIn, UserPlus, ShieldCheck, User, GraduationCap } from "@phosphor-icons/react";
import { equivalencyApi } from "../../infrastructure/repositories/equivalency-api";
import type { AuthResponseDto } from "../../domain/entities/equivalency";

interface LoginPageProps {
  onAuthenticated: (auth: AuthResponseDto) => void;
}

export function LoginPage({ onAuthenticated }: LoginPageProps) {
  const [mode, setMode] = useState<"login" | "register">("login");
  const [fullName, setFullName] = useState("");
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      setBusy(true);
      setError("");
      const res =
        mode === "login"
          ? await equivalencyApi.login(username, password)
          : await equivalencyApi.register(fullName, username, password);
      onAuthenticated(res);
    } catch (err) {
      setError(err instanceof Error ? err.message : "تعذر تسجيل الدخول.");
    } finally {
      setBusy(false);
    }
  };

  const quickLogin = async (u: string, p: string) => {
    try {
      setBusy(true);
      setError("");
      const res = await equivalencyApi.login(u, p);
      onAuthenticated(res);
    } catch (err) {
      setError(err instanceof Error ? err.message : "تعذر تسجيل الدخول.");
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="min-h-screen bg-gradient-to-br from-[#0B3553] via-[#0E4368] to-[#072338] flex items-center justify-center p-4">
      <div className="w-full max-w-4xl grid grid-cols-1 md:grid-cols-2 rounded-3xl bg-white shadow-2xl overflow-hidden border border-white/15">
        {/* Right/Top Brand Panel */}
        <div className="bg-gradient-to-b from-[#F8FAFC] to-[#EEF4F9] p-8 flex flex-col items-center justify-center text-center border-b md:border-b-0 md:border-l border-slate-200">
          <img
            src="/nvu-logo.png"
            alt="شعار جامعة وادي النيل"
            className="h-44 w-auto object-contain drop-shadow-sm"
          />
          <h1 className="mt-4 text-2xl font-extrabold text-[#0B3553]">
            جامعة وادي النيل
          </h1>
          <p className="text-sm font-semibold text-[#0077C8] mt-1">
            نظام المقاصة الأكاديمية ومعادلة المقررات
          </p>
          <p className="mt-3 text-xs text-slate-600 leading-relaxed max-w-xs">
            منصة متكاملة لاستقبال طلبات المعادلة، استخراج اللوائح وبيانات الدرجات، والمقارنة الذكية أمام لائحة الكلية تحت إشراف أدمن المقاصة.
          </p>

          <div className="mt-6 w-full space-y-2 text-right">
            <div className="text-[11px] font-bold text-slate-500 uppercase tracking-wide">
              دخول سريع للتجربة حسب الدور:
            </div>
            <button
              type="button"
              disabled={busy}
              onClick={() => void quickLogin("admin", "Admin@123")}
              className="w-full flex items-center justify-between rounded-xl border border-[#0B3553]/20 bg-white px-3.5 py-2.5 text-xs font-bold text-[#0B3553] hover:border-[#F58220] hover:bg-[#FFF8F1] transition"
            >
              <span className="flex items-center gap-2">
                <ShieldCheck size={18} className="text-[#F58220]" />
                أدمن المقاصة (صلاحية كاملة + مراجعة الطلبات)
              </span>
              <span className="text-[11px] text-slate-400">admin</span>
            </button>
            <button
              type="button"
              disabled={busy}
              onClick={() => void quickLogin("staff", "Staff@123")}
              className="w-full flex items-center justify-between rounded-xl border border-slate-200 bg-white px-3.5 py-2.5 text-xs font-bold text-[#0B3553] hover:border-[#0077C8] hover:bg-[#F0F8FF] transition"
            >
              <span className="flex items-center gap-2">
                <User size={18} className="text-[#0077C8]" />
                موظف شؤون الطلاب (رفع وإرسال الطلبات)
              </span>
              <span className="text-[11px] text-slate-400">staff</span>
            </button>
            <button
              type="button"
              disabled={busy}
              onClick={() => void quickLogin("student", "Student@123")}
              className="w-full flex items-center justify-between rounded-xl border border-slate-200 bg-white px-3.5 py-2.5 text-xs font-bold text-[#0B3553] hover:border-[#0077C8] hover:bg-[#F0F8FF] transition"
            >
              <span className="flex items-center gap-2">
                <GraduationCap size={18} className="text-emerald-600" />
                طالب محول (تقديم طلب ومتابعة الحالة)
              </span>
              <span className="text-[11px] text-slate-400">student</span>
            </button>
          </div>
        </div>

        {/* Left/Bottom Auth Form */}
        <div className="p-8 flex flex-col justify-center">
          <div className="flex gap-2 rounded-xl bg-slate-100 p-1 mb-6">
            <button
              type="button"
              onClick={() => {
                setMode("login");
                setError("");
              }}
              className={`flex-1 rounded-lg py-2 text-sm font-bold transition ${
                mode === "login" ? "bg-[#0B3553] text-white shadow-sm" : "text-slate-600 hover:text-[#0B3553]"
              }`}
            >
              تسجيل الدخول
            </button>
            <button
              type="button"
              onClick={() => {
                setMode("register");
                setError("");
              }}
              className={`flex-1 rounded-lg py-2 text-sm font-bold transition ${
                mode === "register" ? "bg-[#0B3553] text-white shadow-sm" : "text-slate-600 hover:text-[#0B3553]"
              }`}
            >
              حساب طالب جديد
            </button>
          </div>

          {error && (
            <div className="mb-4 rounded-xl border border-rose-200 bg-rose-50 px-3.5 py-2.5 text-xs font-semibold text-rose-800">
              {error}
            </div>
          )}

          <form onSubmit={handleSubmit} className="space-y-4">
            {mode === "register" && (
              <div>
                <label className="block text-xs font-bold text-slate-700 mb-1.5">الاسم الكامل</label>
                <input
                  required
                  value={fullName}
                  onChange={(e) => setFullName(e.target.value)}
                  placeholder="مثال: أحمد محمد حسن"
                  className="w-full rounded-xl border border-slate-300 bg-slate-50 px-3.5 py-2.5 text-sm focus:border-[#0077C8] focus:bg-white focus:outline-none"
                />
              </div>
            )}

            <div>
              <label className="block text-xs font-bold text-slate-700 mb-1.5">اسم المستخدم</label>
              <input
                required
                value={username}
                onChange={(e) => setUsername(e.target.value)}
                placeholder="أدخل اسم المستخدم"
                className="w-full rounded-xl border border-slate-300 bg-slate-50 px-3.5 py-2.5 text-sm focus:border-[#0077C8] focus:bg-white focus:outline-none"
              />
            </div>

            <div>
              <label className="block text-xs font-bold text-slate-700 mb-1.5">كلمة المرور</label>
              <input
                required
                type="password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                placeholder="••••••••"
                className="w-full rounded-xl border border-slate-300 bg-slate-50 px-3.5 py-2.5 text-sm focus:border-[#0077C8] focus:bg-white focus:outline-none"
              />
            </div>

            <button
              type="submit"
              disabled={busy}
              className="w-full inline-flex items-center justify-center gap-2 rounded-xl bg-[#F58220] px-4 py-3 text-sm font-bold text-white shadow-md hover:bg-[#D96B0D] transition disabled:opacity-50"
            >
              {mode === "login" ? <SignIn size={18} /> : <UserPlus size={18} />}
              {busy ? "جاري التحقق..." : mode === "login" ? "دخول للنظام" : "إنشاء حساب طالب"}
            </button>
          </form>
        </div>
      </div>
    </div>
  );
}
