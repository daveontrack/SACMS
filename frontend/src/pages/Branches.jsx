import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

export default function Branches() {
  const qc = useQueryClient();
  const [search, setSearch] = useState('');
  const [region, setRegion] = useState('');
  const [status, setStatus] = useState('');
  const [editing, setEditing] = useState(null);
  const [detail, setDetail] = useState(null);
  const [empBranch, setEmpBranch] = useState(null);
  const [empUserId, setEmpUserId] = useState('');

  const params = new URLSearchParams();
  if (search) params.set('search', search);
  if (region) params.set('region', region);
  if (status !== '') params.set('active', status);

  const { data } = useQuery({ queryKey: ['branches', search, region, status], queryFn: async () => (await api.get(`/branches?${params.toString()}`)).data });
  const branches = data || [];
  const stats = { total: branches.length, active: branches.filter(b=>b.isActive).length, main: branches.filter(b=>b.isMainBranch).length };

  const [form, setForm] = useState({ name: '', code: '', region: '', isMainBranch: false });
  const create = useMutation({ mutationFn: (d) => api.post('/branches', d), onSuccess: () => { qc.invalidateQueries({ queryKey: ['branches'] }); setForm({ name: '', code: '', region: '', isMainBranch: false }); } });
  const toggle = useMutation({ mutationFn: ({ id, active, force }) => api.patch(`/branches/${id}/status?isActive=${active}&force=${force||false}`), onSuccess: () => qc.invalidateQueries({ queryKey: ['branches'] }) });
  const setMain = useMutation({ mutationFn: (id) => api.patch(`/branches/${id}/set-main`), onSuccess: () => qc.invalidateQueries({ queryKey: ['branches'] }) });
  const update = useMutation({ mutationFn: ({ id, d }) => api.put(`/branches/${id}`, d), onSuccess: () => { qc.invalidateQueries({ queryKey: ['branches'] }); setEditing(null); } });
  const assign = useMutation({ mutationFn: ({ id, userId }) => api.post(`/branches/${id}/employees`, { userId }), onSuccess: () => qc.invalidateQueries({ queryKey: ['branches'] }) });

  const { data: employees } = useQuery({ queryKey: ['branchEmployees', empBranch], queryFn: async () => empBranch ? (await api.get(`/branches/${empBranch}/employees`)).data : [], enabled: !!empBranch });

  const regions = [...new Set(branches.map(b=>b.region).filter(Boolean))];

  return (
    <div className="space-y-4">
      <h2 className="text-2xl font-bold text-[#173D2A]">Branches</h2>

      <div className="grid grid-cols-3 gap-3">
        <Card><CardContent><div className="text-sm text-gray-500">Total</div><div className="text-2xl font-bold">{stats.total}</div></CardContent></Card>
        <Card><CardContent><div className="text-sm text-gray-500">Active</div><div className="text-2xl font-bold">{stats.active}</div></CardContent></Card>
        <Card><CardContent><div className="text-sm text-gray-500">Main</div><div className="text-2xl font-bold">{stats.main}</div></CardContent></Card>
      </div>

      <Card><CardContent>
        <div className="flex flex-wrap gap-3">
          <input placeholder="Name" value={form.name} onChange={e=>setForm({...form,name:e.target.value})} className="border rounded px-3 py-2" />
          <input placeholder="Code" value={form.code} onChange={e=>setForm({...form,code:e.target.value})} className="border rounded px-3 py-2" />
          <input placeholder="Region" value={form.region} onChange={e=>setForm({...form,region:e.target.value})} className="border rounded px-3 py-2" />
          <label className="flex items-center gap-2"><input type="checkbox" checked={form.isMainBranch} onChange={e=>setForm({...form,isMainBranch:e.target.checked})} /> Main</label>
          <Button onClick={() => create.mutate({ name: form.name, code: form.code, region: form.region, isMainBranch: form.isMainBranch })}>Create</Button>
        </div>
      </CardContent></Card>

      <Card><CardContent>
        <div className="flex flex-wrap gap-3 mb-3">
          <input placeholder="Search" value={search} onChange={e=>setSearch(e.target.value)} className="border rounded px-3 py-2" />
          <select value={region} onChange={e=>setRegion(e.target.value)} className="border rounded px-3 py-2">
            <option value="">All regions</option>
            {regions.map(r => <option key={r} value={r}>{r}</option>)}
          </select>
          <select value={status} onChange={e=>setStatus(e.target.value)} className="border rounded px-3 py-2">
            <option value="">All</option>
            <option value="true">Active</option>
            <option value="false">Inactive</option>
          </select>
        </div>
      </CardContent></Card>

      <Card><CardContent className="p-0">
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr><th className="text-left p-3">Name</th><th className="text-left p-3">Code</th><th className="text-left p-3">Region</th><th className="text-left p-3">Main</th><th className="text-left p-3">Active</th><th className="text-left p-3">Actions</th></tr></thead>
          <tbody>{branches.map(b => (
            <tr key={b.id} className="border-t">
              <td className="p-3">{b.name}</td><td className="p-3">{b.code}</td><td className="p-3">{b.region}</td><td className="p-3">{b.isMainBranch?'*':''}</td>
              <td className="p-3">{b.isActive?'Yes':'No'}</td>
              <td className="p-3 flex gap-2 flex-wrap">
                <Link to={`/branches/${b.id}`} className="text-[#2E7D32] underline">Open</Link>
                <Button onClick={() => setDetail(b)}>Details</Button>
                <Button onClick={() => setEditing(b)}>Edit</Button>
                {!b.isMainBranch && <Button onClick={() => setMain.mutate(b.id)}>Set Main</Button>}
                <Button onClick={() => toggle.mutate({ id: b.id, active: !b.isActive })}>{b.isActive?'Deactivate':'Activate'}</Button>
                <Button onClick={() => setEmpBranch(b.id)}>Employees</Button>
              </td>
            </tr>
          ))}</tbody>
        </table>
      </CardContent></Card>

      {detail && (
        <Card><CardContent>
          <h3 className="font-bold mb-2">Branch Details: {detail.name}</h3>
          <div className="text-sm space-y-1">
            <div>Code: {detail.code}</div>
            <div>Region: {detail.region}</div>
            <div>Phone: {detail.phone}</div>
            <div>Email: {detail.email}</div>
            <div>Address: {detail.streetAddress || detail.address}</div>
          </div>
          <Button onClick={() => setDetail(null)}>Close</Button>
        </CardContent></Card>
      )}

      {editing && (
        <Card><CardContent>
          <h3 className="font-bold mb-2">Edit Branch</h3>
          <div className="flex flex-wrap gap-3">
            <input placeholder="Name" defaultValue={editing.name} id="ename" className="border rounded px-3 py-2" />
            <input placeholder="Code" defaultValue={editing.code} id="ecode" className="border rounded px-3 py-2" />
            <input placeholder="Region" defaultValue={editing.region} id="eregion" className="border rounded px-3 py-2" />
            <Button onClick={() => update.mutate({ id: editing.id, d: { name: document.getElementById('ename').value, code: document.getElementById('ecode').value, region: document.getElementById('eregion').value, isMainBranch: editing.isMainBranch } })}>Save</Button>
            <Button onClick={() => setEditing(null)}>Cancel</Button>
          </div>
        </CardContent></Card>
      )}

      {empBranch && (
        <Card><CardContent>
          <h3 className="font-bold mb-2">Employees of {branches.find(b=>b.id===empBranch)?.name}</h3>
          <div className="flex gap-2 mb-3">
            <input placeholder="User ID" value={empUserId} onChange={e=>setEmpUserId(e.target.value)} className="border rounded px-3 py-2" />
            <Button onClick={() => assign.mutate({ id: empBranch, userId: empUserId })}>Assign</Button>
            <Button onClick={() => setEmpBranch(null)}>Close</Button>
          </div>
          <ul c
className="text-sm">{(employees||[]).map(e => <li key={e.userId}>{e.fullName} ({e.email}) - {e.roles.join(', ')}</li>)}</ul>
        </CardContent></Card>
      )}
    </div>
  );
}
