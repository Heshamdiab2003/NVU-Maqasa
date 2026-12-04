import { useEffect, useState } from "react";
import { UsersThree, UserPlus, ShieldCheck } from "@phosphor-icons/react";
import { equivalencyApi } from "../../infrastructure/repositories/equivalency-api";
import type { UserDto, UserRole } from "../../domain/entities/equivalency";

const roleLabels: Record<UserRole, { label: string; desc: string; badge: string }> = {
  Admin: {
    label: "أدمن المقاصة",
    desc: "صلاحية كاملة: مراجعة كل الطلبات، اعتماد/رفض، تعديل اللائحة، إدارة المستخدمين.",
    badge: "bg-[#FFF3E6] text-[#D96B0D] border-[#F58220]/30",
  },
  Staff: {
    label: "موظف شؤون الطلاب",
    desc: "رفع مستندات الطلاب، تعديل الجداول، وإرسال طلبات المقاصة لأدمن المقاصة.",
    badge: "bg-[#E6F2FA] text-[#0077C8] border-[#0077C8]/30",
  },
  Student: {
    label: "طالب محول",
    desc: "تقديم طلب مقاصة جديد ومتابعة حالة طلباته وملاحظات الأدمن.",
    badge: "bg-emerald-50 text-emerald-700 border-emerald-200",
  },
};

export function UsersPage() {
  const [users, setUsers] = useState<UserDto[]>([]);
  const [fullName, setFullName] = useState("");
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [role, setRole] = useState<UserRole>("Staff");
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);

  const loadUsers = async () => {
    try {
      setLoading(true);
      const data = await equivalencyApi.getUsers();
      setUsers(data);
    } catch (e) {
      setError(e instanceof Error ? e.message : "تعذر تحميل المستخدمين.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void loadUsers();
  }, []);

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      setError("");
      await equivalencyApi.createUser({ fullName, username, password, role });
      setFullName("");
      setUsername("");
      setPassword("");
      await loadUsers();
    } catch (err) {
      setError(err instanceof Error ? err.message : "تعذر إنشاء المستخدم.");
    }
  };

  const handleRoleUpdate = async (u: UserDto, nextRole: UserRole, nextActive: boolean) => {
    await equivalencyApi.updateUserRole(u.id, nextRole, nextActive);
    await loadUsers();
  };

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-2.5">
        <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-[#0B3553] text-white">
          <UsersThree size={22} />
        </div>
        <div>
          <h2 className="text-xl font-extrabold text-[#0B3553]">إدارة المستخدمين والأدوار والصلاحيات</h2>
          <p className="text-xs text-slate-500">تحكم في حسابات أدمن المقاصة، موظفي شؤون الطلاب، والطلاب المحولين.</p>
        </div>
      </div>

      {/* Role Cards */}
      <div className="grid grid-cols-1 gap-4 md:grid-cols-3">
        {(Object.keys(roleLabels) as UserRole[]).map((r) => (
          <div key={r} className="rounded-2xl border border-slate-200 bg-white p-4 shadow-sm">
            <div className="flex items-center justify-between">
              <span className={`rounded-full border px-3 py-0.5 text-xs font-bold ${roleLabels[r].badge}`}>
                {roleLabels[r].label}
              </span>
              <ShieldCheck size={18} className="text-[#0B3553]" />
            </div>
            <p className="mt-2.5 text-xs text-slate-600 leading-relaxed">{roleLabels[r].desc}</p>
          </div>
        ))}
      </div>

      {error && (
        <div className="rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-xs font-bold text-rose-800">
          {error}
        </div>
      )}

      {/* Create User Form */}
      <form onSubmit={handleCreate} className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm space-y-4">
        <h3 className="flex items-center gap-2 text-sm font-extrabold text-[#0B3553]">
          <UserPlus size={18} className="text-[#F58220]" />
          إضافة مستخدم جديد
        </h3>
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-4">
          <input
            required
            placeholder="الاسم الكامل"
            value={fullName}
            onChange={(e) => setFullName(e.target.value)}
            className="rounded-xl border border-slate-300 px-3 py-2 text-sm"
          />
          <input
            required
            placeholder="اسم المستخدم"
            value={username}
            onChange={(e) => setUsername(e.target.value)}
            className="rounded-xl border border-slate-300 px-3 py-2 text-sm"
          />
          <input
            required
            type="password"
            placeholder="كلمة المرور"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            className="rounded-xl border border-slate-300 px-3 py-2 text-sm"
          />
          <select
            value={role}
            onChange={(e) => setRole(e.target.value as UserRole)}
            className="rounded-xl border border-slate-300 px-3 py-2 text-sm font-semibold"
          >
            <option value="Admin">أدمن المقاصة (Admin)</option>
            <option value="Staff">موظف شؤون الطلاب (Staff)</option>
            <option value="Student">طالب محول (Student)</option>
          </select>
        </div>
        <button
          type="submit"
          className="rounded-xl bg-[#0B3553] px-5 py-2 text-sm font-bold text-white hover:bg-[#072338] transition"
        >
          إنشاء الحساب
        </button>
      </form>

      {/* Users Table */}
      <div className="overflow-x-auto rounded-2xl border border-slate-200 bg-white shadow-sm">
        <table className="w-full text-right text-sm">
          <thead className="bg-[#0B3553] text-xs font-bold text-white">
            <tr>
              <th className="px-4 py-3">الاسم الكامل</th>
              <th className="px-4 py-3">اسم المستخدم</th>
              <th className="px-4 py-3">الدور</th>
              <th className="px-4 py-3">الحالة</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr>
                <td colSpan={4} className="px-4 py-6 text-center text-slate-500">جاري التحميل...</td>
              </tr>
            ) : (
              users.map((u) => (
                <tr key={u.id} className="border-t border-slate-100">
                  <td className="px-4 py-3 font-semibold">{u.fullName}</td>
                  <td className="px-4 py-3 text-slate-600">{u.username}</td>
                  <td className="px-4 py-3">
                    <select
                      value={u.role}
                      onChange={(e) => void handleRoleUpdate(u, e.target.value as UserRole, u.isActive)}
                      className="rounded-lg border border-slate-300 bg-white px-2.5 py-1 text-xs font-bold text-[#0B3553]"
                    >
                      <option value="Admin">أدمن المقاصة</option>
                      <option value="Staff">موظف شؤون الطلاب</option>
                      <option value="Student">طالب محول</option>
                    </select>
                  </td>
                  <td className="px-4 py-3">
                    <button
                      type="button"
                      onClick={() => void handleRoleUpdate(u, u.role, !u.isActive)}
                      className={`rounded-full px-3 py-1 text-xs font-bold ${
                        u.isActive ? "bg-emerald-100 text-emerald-800" : "bg-rose-100 text-rose-800"
                      }`}
                    >
                      {u.isActive ? "نشط" : "موقوف"}
                    </button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}
