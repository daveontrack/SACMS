import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

export default function Settings() {
  const qc = useQueryClient();
  const { data } = useQuery({ queryKey: ['settings'], queryFn: async () => (await api.get('/settings')).data });
  const [key, setKey] = useState('');
  const [value, setValue] = useState('');
  const upsert = useMutation({ mutationFn: (d) => api.post('/settings', d), onSuccess: () => { qc.invalidateQueries({ queryKey: ['settings'] }); setKey(''); setValue(''); } });
  const items = data || [];
  return (
    <div className="space-y-4">
      <h2 className="text-2xl font-bold text-[#173D2A]">Settings</h2>
      <Card><CardContent>
        <div className="flex gap-3">
          <input placeholder="Key" value={key} onChange={e => setKey(e.target.value)} className="border rounded px-3 py-2" />
          <input placeholder="Value" value={value} onChange={e => setValue(e.target.value)} className="border rounded px-3 py-2" />
          <Button onClick={() => upsert.mutate({ key, value })}>Save</Button>
        </div>
      </CardContent></Card>
      <Card><CardContent className="p-0">
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr><th className="text-left p-3">Key</th><th className="text-left p-3">Value</th><th className="text-left p-3">Group</th></tr></thead>
          <tbody>{items.map(s => (
            <tr key={s.id} className="border-t"><td className="p-3">{s.key}</td><td className="p-3">{s.value}</td><td className="p-3">{s.group}</td></tr>
          ))}</tbody>
        </table>
      </CardContent></Card>
    </div>
  );
}
