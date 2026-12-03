import { useParams, Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';

const money = (v) => `${Number(v ?? 0).toLocaleString('en-ET', { minimumFractionDigits: 2 })} ETB`;
const date = (v) => v ? new Date(v).toLocaleString('en-GB') : '-';

export default function SupplierDetails() {
  const { id } = useParams();
  const supplier = useQuery({ queryKey: ['supplier', id], queryFn: async () => (await api.get(`/suppliers/${id}`)).data });
  const balance = useQuery({ queryKey: ['supplier-balance', id], queryFn: async () => (await api.get(`/suppliers/${id}/balance`)).data });
  const purchases = useQuery({ queryKey: ['supplier-purchases', id], queryFn: async () => (await api.get(`/suppliers/${id}/purchases`)).data });
  const payments = useQuery({ queryKey: ['supplier-payments', id], queryFn: async () => (await api.get(`/suppliers/${id}/payments`)).data });

  if (supplier.isLoading) return <div className="p-6">Loading supplier...</div>;
  if (supplier.isError) return <div className="p-6 text-red-600">Unable to load supplier. <Link className="underline" to="/suppliers">Back to suppliers</Link></div>;
  const s = supplier.data;

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h2 className="text-2xl font-bold text-[#173D2A]">{s.supplierName}</h2>
        <Link to="/suppliers" className="text-sm underline">Back to suppliers</Link>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-3 gap-3">
        <Card><CardContent>
          <div className="text-xs text-gray-500">Profile</div>
          <div className="mt-2 text-sm space-y-1">
            <div>Code: {s.supplierCode || '-'}</div>
            <div>Type: {s.supplierType}</div>
            <div>Contact: {s.contactPerson || '-'}</div>
            <div>Phone: {s.phone}</div>
            <div>Email: {s.email || '-'}</div>
          </div>
        </CardContent></Card>
        <Card><CardContent>
          <div className="text-xs text-gray-500">Address</div>
          <div className="mt-2 text-sm space-y-1">
            <div>Region: {s.region || '-'}</div>
            <div>Zone: {s.zone || '-'}</div>
            <div>Woreda: {s.woreda || '-'}</div>
            <div>TIN: {s.tin || '-'}</div>
            <div>Terms: {s.paymentTerms || '-'}</div>
          </div>
        </CardContent></Card>
        <Card><CardContent>
          <div className="text-xs text-gray-500">Balance</div>
          <div className="mt-2 text-sm space-y-1">
            <div>Outstanding: <span className="font-semibold">{money(balance.data?.outstandingBalance ?? s.outstandingBalance)}</span></div>
            <div>Credit limit: {money(balance.data?.creditLimit ?? s.creditLimit)}</div>
            <div>Available: {money(balance.data?.availableCredit ?? s.availableCredit)}</div>
          </div>
        </CardContent></Card>
      </div>

      <Card><CardContent className="p-0">
        <h3 className="p-3 font-semibold">Purchase history</h3>
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr>
            <th className="text-left p-3">Purchase #</th><th className="text-left p-3">Date</th><th className="text-left p-3">Status</th><th className="text-left p-3">Total</th><th className="text-left p-3">Paid</th>
          </tr></thead>
          <tbody>
            {(purchases.data || []).map(p => (
              <tr key={p.id} className="border-t">
                <td className="p-3"><Link className="underline" to={`/purchases/${p.id}`}>{p.purchaseNumber}</Link></td>
                <td className="p-3">{date(p.purchaseDate)}</td>
                <td className="p-3">{p.status}</td>
                <td className="p-3">{money(p.totalAmount)}</td>
                <td className="p-3">{money(p.paidAmount)}</td>
              </tr>
            ))}
          </tbody>
        </table>
        {!purchases.isLoading && (purchases.data || []).length === 0 && <div className="p-4 text-gray-500">No purchases recorded.</div>}
      </CardContent></Card>

      <Card><CardContent className="p-0">
        <h3 className="p-3 font-semibold">Payments</h3>
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr>
            <th className="text-left p-3">Payment #</th><th className="text-left p-3">Date</th><th className="text-left p-3">Method</th><th className="text-left p-3">Amount</th><th className="text-left p-3">Status</th>
          </tr></thead>
          <tbody>
            {(payments.data || []).map(p => (
              <tr key={p.id} className="border-t">
                <td className="p-3">{p.paymentNumber}</td>
                <td className="p-3">{date(p.paymentDate)}</td>
                <td className="p-3">{p.method}</td>
                <td className="p-3">{money(p.amount)}</td>
                <td className="p-3">{p.status}</td>
              </tr>
            ))}
          </tbody>
        </table>
        {!payments.isLoading && (payments.data || []).length === 0 && <div className="p-4 text-gray-500">No payments recorded.</div>}
      </CardContent></Card>
    </div>
  );
}