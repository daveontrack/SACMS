import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';

export default function AuditLogs() {
  const [page, setPage] = useState(1);
  const { data } = useQuery({ queryKey: ['audit-logs', page], queryFn: async () => (await api.get('/audit-logs', { params: { page, pageSize: 20 } })).data });
  return (
    <div className="space-y-4">
      <h2 className="text-2xl font-bold text-[#173D2A]">Audit Logs</h2>
      <div className="space-y-2">
        {(data?.items || []).map(a => (
          <Card key={a.id}><CardContent>
            <div className="font-semibold">{a.action} - {a.entity}</div>
            <div className="text-xs text-gray-400">{a.timestamp} {a.ipAddress}</div>
          </CardContent></Card>
        ))}
      </div>
      <div className="flex gap-2">
        <button onClick={() => setPage(p => Math.max(1, p - 1))} className="border rounded px-3 py-1">Prev</button>
        <button onClick={() => setPage(p => p + 1)} className="border rounded px-3 py-1">Next</button>
      </div>
    </div>
  );
}