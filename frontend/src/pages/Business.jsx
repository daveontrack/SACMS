import { useState, useEffect } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

const tabs = ['Profile', 'Settings', 'Invoice'];

export default function Business() {
  const qc = useQueryClient();
  const [tab, setTab] = useState('Profile');
  const { data: profile } = useQuery({ queryKey: ['biz-profile'], queryFn: async () => (await api.get('/business/profile')).data });
  const { data: settings } = useQuery({ queryKey: ['biz-settings'], queryFn: async () => (await api.get('/business/settings')).data });
  const { data: inv } = useQuery({ queryKey: ['biz-invoice'], queryFn: async () => (await api.get('/business/invoice-settings')).data });

  const saveProfile = useMutation({ mutationFn: (d) => api.put('/business/profile', d), onSuccess: () => qc.invalidateQueries({ queryKey: ['biz-profile'] }) });
  const saveSettings = useMutation({ mutationFn: (d) => api.put('/business/settings', d), onSuccess: () => qc.invalidateQueries({ queryKey: ['biz-settings'] }) });
  const saveInv = useMutation({ mutationFn: (d) => api.put('/business/invoice-settings', d), onSuccess: () => qc.invalidateQueries({ queryKey: ['biz-invoice'] }) });
  const uploadLogo = useMutation({ mutationFn: (f) => { const fd = new FormData(); fd.append('file', f); return api.post('/business/profile/logo', fd, { headers: { 'Content-Type': 'multipart/form-data' } }); }, onSuccess: () => qc.invalidateQueries({ queryKey: ['biz-profile'] }) });

  return (
    <div className="space-y-4">
      <h2 className="text-2xl font-bold text-[#173D2A]">Business</h2>
      <div className="flex gap-2">
        {tabs.map(t => <button key={t} onClick={() => setTab(t)} className={`px-4 py-2 rounded ${tab===t?'bg-[#173D2A] text-white':'bg-white'}`}>{t}</button>)}
      </div>
      {tab === 'Profile' && <ProfileForm data={profile} onSave={saveProfile.mutate} onLogo={uploadLogo.mutate} />}
      {tab === 'Settings' && <SettingsForm data={settings} onSave={saveSettings.mutate} />}
      {tab === 'Invoice' && <InvoiceForm data={inv} onSave={saveInv.mutate} />}
    </div>
  );
}

function ProfileForm({ data, onSave, onLogo }) {
  const [form, setForm] = useState({});
  useEffect(() => { if (data) setForm(data); }, [data]);
  const set = (k, v) => setForm(f => ({ ...f, [k]: v }));
  const submit = (e) => { e.preventDefault(); onSave({ legalName: form.legalName, displayName: form.displayName, businessType: form.businessType, email: form.email, phone: form.phone, alternativePhone: form.alternativePhone, website: form.website, tin: form.tin, registrationNumber: form.registrationNumber, address: form.address, region: form.region, zone: form.zone, woreda: form.woreda, kebele: form.kebele, streetOrBuilding: form.streetOrBuilding, description: form.description, isActive: form.isActive ?? true }); };
  return (
    <Card><CardContent>
      <form onSubmit={submit} className="grid grid-cols-1 md:grid-cols-2 gap-3">
        <input placeholder="Legal Name" value={form.legalName||''} onChange={e=>set('legalName',e.target.value)} className="border rounded px-3 py-2" required />
        <input placeholder="Display Name" value={form.displayName||''} onChange={e=>set('displayName',e.target.value)} className="border rounded px-3 py-2" required />
        <select value={form.businessType||'Other'} onChange={e=>set('businessType',e.target.value)} className="border rounded px-3 py-2">
          {['SoleProprietorship','Partnership','PrivateLimitedCompany','ShareCompany','Cooperative','Other'].map(b=><option key={b} value={b}>{b}</option>)}
        </select>
        <input placeholder="Email" value={form.email||''} onChange={e=>set('email',e.target.value)} className="border rounded px-3 py-2" />
        <input placeholder="Phone" value={form.phone||''} onChange={e=>set('phone',e.target.value)} className="border rounded px-3 py-2" />
        <input placeholder="Alt Phone" value={form.alternativePhone||''} onChange={e=>set('alternativePhone',e.target.value)} className="border rounded px-3 py-2" />
        <input placeholder="Website" value={form.website||''} onChange={e=>set('website',e.target.value)} className="border rounded px-3 py-2" />
        <input placeholder="TIN" value={form.tin||''} onChange={e=>set('tin',e.target.value)} className="border rounded px-3 py-2" />
        <input placeholder="Registration Number" value={form.registrationNumber||''} onChange={e=>set('registrationNumber',e.target.value)} className="border rounded px-3 py-2" />
        <input placeholder="Region" value={form.region||''} onChange={e=>set('region',e.target.value)} className="border rounded px-3 py-2" />
        <input placeholder="Zone" value={form.zone||''} onChange={e=>set('zone',e.target.value)} className="border rounded px-3 py-2" />
        <input placeholder="Woreda" value={form.woreda||''} onChange={e=>set('woreda',e.target.value)} className="border rounded px-3 py-2" />
        <input placeholder="Kebele" value={form.kebele||''} onChange={e=>set('kebele',e.target.value)} className="border rounded px-3 py-2" />
        <input placeholder="Street/Building" value={form.streetOrBuilding||''} onChange={e=>set('streetOrBuilding',e.target.value)} className="border rounded px-3 py-2" />
        <textarea placeholder="Address" value={form.address||''} onChange={e=>set('address',e.target.value)} className="border rounded px-3 py-2 md:col-span-2" />
        <textarea placeholder="Description" value={form.description||''} onChange={e=>set('description',e.target.value)} className="border rounded px-3 py-2 md:col-span-2" />
        <div className="md:col-span-2 flex items-center gap-3">
          <input type="file" accept="image/png,image/jpeg,image/webp" onChange={e => e.target.files[0] && onLogo(e.target.files[0])} />
          {form.logoUrl && <img src={form.logoUrl} alt="logo" className="h-12" />}
          <Button type="submit">Save Profile</Button>
        </div>
      </form>
    </CardContent></Card>
  );
}

function SettingsForm({ data, onSave }) {
  const [form, setForm] = useState({});
  useEffect(() => { if (data) setForm(data); }, [data]);
  const set = (k, v) => setForm(f => ({ ...f, [k]: v }));
  const submit = (e) => { e.preventDefault(); onSave({ currency: form.currency, currencySymbol: form.currencySymbol, taxRate: Number(form.taxRate), vatEnabled: form.vatEnabled, taxInclusive: form.taxInclusive, taxLabel: form.taxLabel, timeZone: form.timeZone, defaultLanguage: form.defaultLanguage }); };
  return (
    <Card><CardContent>
      <form onSubmit={submit} className="grid grid-cols-1 md:grid-cols-2 gap-3">
        <input placeholder="Currency" value={form.currency||'ETB'} onChange={e=>set('currency',e.target.value)} className="border rounded px-3 py-2" />
        <input placeholder="Symbol" value={form.currencySymbol||'ብር'} onChange={e=>set('currencySymbol',e.target.value)} className="border rounded px-3 py-2" />
        <input type="number" step="0.01" placeholder="Tax Rate" value={form.taxRate??15} onChange={e=>set('taxRate',e.target.value)} className="border rounded px-3 py-2" />
        <input placeholder="Tax Label" value={form.taxLabel||'VAT'} onChange={e=>set('taxLabel',e.target.value)} className="border rounded px-3 py-2" />
        <label className="flex items-center gap-2"><input type="checkbox" checked={!!form.vatEnabled} onChange={e=>set('vatEnabled',e.target.checked)} /> VAT Enabled</label>
        <label className="flex items-center gap-2"><input type="checkbox" checked={!!form.taxInclusive} onChange={e=>set('taxInclusive',e.target.checked)} /> Tax Inclusive</label>
        <input placeholder="Timezone" value={form.timeZone||'Africa/Addis_Ababa'} onChange={e=>set('timeZone',e.target.value)} className="border rounded px-3 py-2" />
        <input placeholder="Default Language" value={form.defaultLanguage||'en'} onChange={e=>set('defaultLanguage',e.target.value)} className="border rounded px-3 py-2" />
        <div className="md:col-span-2"><Button type="submit">Save Settings</Button></div>
      </form>
    </CardContent></Card>
  );
}

function InvoiceForm({ data, onSave }) {
  const [form, setForm] = useState({});
  useEffect(() => { if (data) setForm(data); }, [data]);
  const set = (k, v) => setForm(f => ({ ...f, [k]: v }));
  const submit = (e) => { e.preventDefault(); onSave({ invoicePrefix: form.invoicePrefix, numberingFormat: form.numberingFormat, footer: form.footer, defaultNotes: form.defaultNotes, showTin: form.showTin, showLogo: form.showLogo }); };
  return (
    <Card><CardContent>
      <form onSubmit={submit} className="grid grid-cols-1 md:grid-cols-2 gap-3">
        <input placeholder="Invoice Prefix" value={form.invoicePrefix||'INV'} onChange={e=>set('invoicePrefix',e.target.value)} className="border rounded px-3 py-2" />
        <input placeholder="Numbering Format" value={form.numberingFormat||'{PREFIX}-{YYYY}-{0000}'} onChange={e=>set('numberingFormat',e.target.value)} className="border rounded px-3 py-2" />
        <textarea placeholder="Footer" value={form.footer||''} onChange={e=>set('footer',e.target.value)} className="border rounded px-3 py-2 md:col-span-2" />
        <textarea placeholder="Default Notes" value={form.defaultNotes||''} onChange={e=>set('defaultNotes',e.target.value)} className="border rounded px-3 py-2 md:col-span-2" />
        <label className="flex items-center gap-2"><input type="checkbox" checked={!!form.showTin} onChange={e=>set('showTin',e.target.checked)} /> Show TIN</label>
        <label className="flex items-center gap-2"><input type="checkbox" checked={!!form.showLogo} onChange={e=>set('showLogo',e.target.checked)} /> Show Logo</label>
        <div className="md:col-span-2"><Button type="submit">Save Invoice Settings</Button></div>
      </form>
    </CardContent></Card>
  );
}
