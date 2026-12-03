import { useQuery } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';

export default function Sales() {
  const { data } = useQuery({ queryKey: ['sales'], queryFn: async () => (await api.get('/sales', { params: { pageSize: 50 } })).data });
  const items = data?.items || [];
  return (
    <div className="space-y-4">
      <h2 className="text-2xl font-bold text-[#173D2A]">Sales History</h2>
      <Card><CardContent className="p-0">
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr><th className="text-left p-3">Invoice</th><th className="text-left p-3">Customer</th><th className="text-left p-3">Date</th><th className="text-left p-3">Total</th><th className="text-left p-3">Paid</th><th className="text-left p-3">Status</th></tr></thead>
          <tbody>{items.map(s => (
            <tr key={s.id} className="border-t">
              <td className="p-3">{s.invoiceNumber}</td><td className="p-3">{s.customerName || 'Walk-in'}</td>
              <td className="p-3">{new Date(s.saleDate).toLocaleString()}</td><td className="p-3">{s.totalAmount}</td>
              <td className="p-3">{s.paidAmount}</td><td className="p-3">{s.status}</td>
            </tr>
          ))}</tbody>
        </table>
      </CardContent></Card>
    </div>
  );
}
