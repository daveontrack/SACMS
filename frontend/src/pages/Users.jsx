import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

export default function Users() {
  const qc = useQueryClient();
  const { data } = useQuery({ queryKey: ['users'], queryFn: async () => (await api.get('/users', { params: { pageSize: 50 } })).data });
  const [form, setForm] = useState({ fullName: '', email: '', password: '', role: 'Salesperson' });
  const create = useMutation({ mutationFn: (d) => api.post('/users', d), onSuccess: () => { qc.invalidateQueries({ queryKey: ['users'] }); } });
  const setStatus = useMutation({
    mutationFn: ({ id, isActive }) => api.patch(`/users/${id}/status`, isActive),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['users'] }),
  });
  const items = data?.items || [];
  const error = create.error || setStatus.error;
  return (
    <div className="space-y-4">
      <h2 className="text-2xl font-bold text-[#173D2A]">Users</h2>
      {error && (
        <div className="rounded border border-red-200 bg-red-50 p-3 text-sm text-red-700">
          {error.response?.data?.message || 'Action failed. Please try again.'}
        </div>
      )}
      <Card><CardContent>
        <form onSubmit={e => { e.preventDefault(); create.mutate(form); }} className="grid grid-cols-1 md:grid-cols-5 gap-3">
          <input placeholder="Full Name" value={form.fullName} onChange={e => setForm({ ...form, fullName: e.target.value })} className="border rounded px-3 py-2" />
          <input placeholder="Email" value={form.email} onChange={e => setForm({ ...form, email: e.target.value })} className="border rounded px-3 py-2" />
          <input type="password" placeholder="Password" value={form.password} onChange={e => setForm({ ...form, password: e.target.value })} className="border rounded px-3 py-2" />
          <select value={form.role} onChange={e => setForm({ ...form, role: e.target.value })} className="border rounded px-3 py-2">
            <option>SuperAdmin</option><option>BusinessOwner</option><option>Manager</option><option>SalesManager</option><option>Salesperson</option><option>Accountant</option>
          </select>
          <Button type="submit">Create</Button>
        </form>
      </CardContent></Card>
      <Card><CardContent className="p-0">
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr><th className="text-left p-3">Name</th><th className="text-left p-3">Email</th><th className="text-left p-3">Roles</th><th className="text-left p-3">Active</th><th className="p-3"></th></tr></thead>
          <tbody>{items.map(u => (
            <tr key={u.id} className="border-t">
              <td className="p-3"><Link to={`/users/${u.id}`} className="text-[#2E7D32] underline">{u.fullName}</Link></td><td className="p-3">{u.email}</td><td className="p-3">{u.roles?.join(', ')}</td><td className="p-3">{u.isActive ? 'Yes' : 'No'}</td>
              <td className="p-3">
                <Button
                  variant={u.isActive ? 'danger' : 'primary'}
                  disabled={setStatus.isPending}
                  onClick={() => setStatus.mutate({ id: u.id, isActive: !u.isActive })}>
                  {u.isActive ? 'Deactivate' : 'Activate'}
                </Button>
              </td>
            </tr>
          ))}</tbody>
        </table>
      </CardContent></Card>
    </div>
  );
}
