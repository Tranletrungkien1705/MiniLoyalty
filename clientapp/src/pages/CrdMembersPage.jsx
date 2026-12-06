/**
 * CrdMembersPage.jsx — Quản lý Hồ sơ Đăng ký & Hội viên Loyalty (Crd_Member).
 * Hỗ trợ tìm kiếm đa điều kiện, luồng phê duyệt 2 cấp với WorkflowStepper,
 * in thẻ thành viên và chỉnh sửa thông tin 89 trường nghiệp vụ.
 */
import React, { useEffect, useState } from 'react'
import { api, downloadCsv, fmtNum } from '../api'
import { Icon, SkeletonRows, WorkflowStepper } from '../components/EnterprisePrimitives'
import { Flash, Modal, Pager, PickerField, RankBadge, StatusBadge, getPropCI } from '../components/UiKit'

const MEMBER_STEPS = ['Khởi tạo (PENDING)', 'Đại lý duyệt (APPROVE1)', 'HTV duyệt (APPROVE2)', 'Kích hoạt thẻ (FINISH)']
function memberStepIndex(status) {
  const s = String(status || '').toUpperCase()
  if (s === 'FINISH' || s === 'APPROVE') return 4
  if (s === 'APPROVE2') return 2
  if (s === 'APPROVE1') return 1
  return 0
}

export default function CrdMembersPage() {
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [onlyActive, setOnlyActive] = useState(false)
  const [filter, setFilter] = useState({
    MemberNo: '', MemberName: '', PhoneNo: '', CarNo: '', VIN: '',
    DLCodeRegis: '', RegisStatus: '', cm_FlagShow: '', SourceRegisType: '',
    Ft_PageIndex: 0, Ft_PageSize: 20
  })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [showCreate, setShowCreate] = useState(false)
  const [detailRow, setDetailRow] = useState(null)
  const [editRow, setEditRow] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const load = async (f = filter, activeOnly = onlyActive) => {
    setLoading(true)
    try {
      const clean = {}
      for (const [k, v] of Object.entries(f)) {
        if (v !== '' && v !== null && v !== undefined) clean[k] = v
      }
      const r = activeOnly ? await api.crdMembersActive(clean) : await api.crdMembersSearch(clean)
      setRows(r.items || [])
      setTotal(r.total || 0)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load(filter, onlyActive) }, [filter.Ft_PageIndex, onlyActive])

  const doAction = async (memberNo, action, label) => {
    try {
      const fn = {
        approveByDealer: api.crdMemberApproveByDealer,
        approve: api.crdMemberApprove,
        finish: api.crdMemberFinish,
        cancel: api.crdMemberCancel,
        delete: api.crdMemberDelete,
      }[action]
      await fn({ MemberNo: memberNo, Remark: `${label} từ React SPA` })
      flash(true, `Đã ${label} hội viên ${memberNo}!`)
      load(filter, onlyActive)
    } catch (e) { flash(false, e.message) }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Quản lý Đăng ký &amp; Hội viên Loyalty <span className="pill">port 1:1 Crd_MemberController.cs — Crd_Member</span></h1>
            <div className="muted">89 cột DB Crd_Member · Luồng duyệt 2 cấp (PENDING → APPROVE1 → APPROVE2 → FINISH) · Tự sinh thẻ Crd_Card</div>
          </div>
          <div className="row">
            <button type="button" className="btn ghost sm" onClick={() => downloadCsv('/api/crd-member/export', filter)}>Xuất CSV (24 cột)</button>
            <button type="button" className="btn sm" onClick={() => setShowCreate(true)}>+ Đăng ký Hội viên</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item"><label>Mã HV</label><input value={filter.MemberNo} onChange={e => setFilter({ ...filter, MemberNo: e.target.value })} placeholder="HV000001" /></div>
          <div className="f-item"><label>Tên hội viên</label><input value={filter.MemberName} onChange={e => setFilter({ ...filter, MemberName: e.target.value })} placeholder="Nguyễn..." /></div>
          <div className="f-item"><label>SĐT</label><input value={filter.PhoneNo} onChange={e => setFilter({ ...filter, PhoneNo: e.target.value })} placeholder="090..." /></div>
          <div className="f-item"><label>Biển số xe</label><input value={filter.CarNo} onChange={e => setFilter({ ...filter, CarNo: e.target.value })} placeholder="30A-..." /></div>
          <div className="f-item"><label>Số VIN</label><input value={filter.VIN} onChange={e => setFilter({ ...filter, VIN: e.target.value })} placeholder="17 ký tự" /></div>
          <div className="f-item" style={{ minWidth: 185 }}>
            <PickerField label="Đại lý ĐK" type="dealer" value={filter.DLCodeRegis} onChange={v => setFilter({ ...filter, DLCodeRegis: v })} />
          </div>
          <div className="f-item">
            <label>Trạng thái ĐK</label>
            <select value={filter.RegisStatus} onChange={e => setFilter({ ...filter, RegisStatus: e.target.value })}>
              <option value="">Tất cả</option>
              <option value="PENDING">PENDING</option>
              <option value="APPROVE1">APPROVE1</option>
              <option value="APPROVE2">APPROVE2</option>
              <option value="FINISH">FINISH</option>
              <option value="CANCEL">CANCEL</option>
            </select>
          </div>
          <div className="f-item">
            <label>Nguồn ĐK</label>
            <select value={filter.SourceRegisType} onChange={e => setFilter({ ...filter, SourceRegisType: e.target.value })}>
              <option value="">Tất cả</option>
              <option value="OFF">OFF (Đại lý)</option>
              <option value="ON">ON (HyundaiMe)</option>
            </select>
          </div>
          <button type="button" className="btn sm" onClick={() => { const nf = { ...filter, Ft_PageIndex: 0 }; setFilter(nf); setOnlyActive(false); load(nf, false) }}>Tìm ĐK</button>
          <button type="button" className="btn info sm" onClick={() => { const nf = { ...filter, Ft_PageIndex: 0 }; setFilter(nf); setOnlyActive(true); load(nf, true) }}>Chỉ Active (APPROVE)</button>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Mã HV / Thẻ</th>
                <th>Khách hàng &amp; SĐT</th>
                <th>Xe (Biển số / VIN)</th>
                <th>Đại lý ĐK</th>
                <th>Hạng</th>
                <th className="right">Điểm KD</th>
                <th>Trạng thái</th>
                <th>Thao tác luồng</th>
              </tr>
            </thead>
            <tbody>
              {loading && <SkeletonRows cols={8} rows={5} />}
              {!loading && rows.length === 0 && <tr><td colSpan={8} className="center muted" style={{ padding: 20 }}>Không có hội viên phù hợp.</td></tr>}
              {!loading && rows.map(m => (
                <tr key={m.memberNo} className="clickable" onClick={() => setDetailRow(m)}>
                  <td>
                    <div className="mono"><b>{m.memberNo}</b></div>
                    <div className="muted mono" style={{ fontSize: 11.5 }}>{m.cc_CardNo || 'Chưa cấp thẻ'}</div>
                  </td>
                  <td>
                    <div><b>{m.memberName}</b></div>
                    <div className="muted" style={{ fontSize: 11.5 }}>{m.phoneNo} · {m.idCardNo || '—'}</div>
                  </td>
                  <td>
                    <div className="mono">{m.carNo}</div>
                    <div className="muted mono" style={{ fontSize: 11 }}>{m.vin} · {m.modelCode}</div>
                  </td>
                  <td>
                    <div className="mono">{m.dlCodeRegis}</div>
                    <div className="muted" style={{ fontSize: 11 }}>{m.mdcp_DLCPName || ''}</div>
                  </td>
                  <td><RankBadge rank={m.cardTypeUse} /></td>
                  <td className="right"><b>{fmtNum(m.pointAvail)}</b></td>
                  <td>
                    <div><StatusBadge value={m.regisStatus} /></div>
                    <div style={{ marginTop: 2 }}><StatusBadge value={m.memberStatus} /></div>
                  </td>
                  <td onClick={e => e.stopPropagation()}>
                    <div className="row" style={{ flexWrap: 'wrap', gap: 4 }}>
                      <button type="button" className="btn ghost xs" onClick={() => setEditRow(m)}>Sửa</button>
                      {m.regisStatus === 'PENDING' && (
                        <>
                          <button type="button" className="btn info xs" onClick={() => doAction(m.memberNo, 'approveByDealer', 'Duyệt ĐL')}>Duyệt ĐL</button>
                          <button type="button" className="btn danger xs" onClick={() => doAction(m.memberNo, 'delete', 'Xóa')}>Xóa</button>
                        </>
                      )}
                      {m.regisStatus === 'APPROVE1' && (
                        <button type="button" className="btn warning xs" onClick={() => doAction(m.memberNo, 'approve', 'Duyệt HTV')}>Duyệt HTV</button>
                      )}
                      {m.regisStatus === 'APPROVE2' && (
                        <button type="button" className="btn success xs" onClick={() => doAction(m.memberNo, 'finish', 'Hoàn tất')}>Hoàn tất</button>
                      )}
                      {m.regisStatus !== 'CANCEL' && m.regisStatus !== 'PENDING' && (
                        <button type="button" className="btn gray xs" onClick={() => doAction(m.memberNo, 'cancel', 'Hủy')}>Hủy</button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Pager
          page={filter.Ft_PageIndex + 1}
          pageSize={filter.Ft_PageSize}
          total={total}
          onPage={p => setFilter({ ...filter, Ft_PageIndex: p - 1 })}
        />
      </div>

      {showCreate && (
        <MemberCreateModal
          onClose={() => setShowCreate(false)}
          onSaved={(m, approved) => {
            setShowCreate(false)
            flash(true, `Đã ${approved ? 'Lưu & Duyệt' : 'Lưu nháp'} hội viên ${m?.memberNo || ''} thành công!`)
            load(filter, onlyActive)
          }}
        />
      )}

      {editRow && (
        <MemberEditModal
          member={editRow}
          onClose={() => setEditRow(null)}
          onSaved={() => {
            setEditRow(null)
            flash(true, `Đã cập nhật hội viên ${editRow.memberNo}!`)
            load(filter, onlyActive)
          }}
        />
      )}

      {detailRow && (
        <Modal
          title={`Hồ sơ Hội viên — ${detailRow.memberNo} (${detailRow.memberName})`}
          size="xl"
          onClose={() => setDetailRow(null)}
          footer={
            <>
              <button type="button" className="btn ghost no-print" onClick={() => window.print()}>
                <Icon name="printer" size={15} /> In thẻ &amp; Hồ sơ
              </button>
              <button type="button" className="btn gray no-print" onClick={() => setDetailRow(null)}>Đóng</button>
            </>
          }
        >
          <WorkflowStepper steps={MEMBER_STEPS} currentIdx={memberStepIndex(detailRow.regisStatus)} />
          <div className="print-card-preview">
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 12, flexWrap: 'wrap' }}>
              <div>
                <div style={{ fontSize: 11, textTransform: 'uppercase', letterSpacing: 1.2, color: '#fde68a', fontWeight: 700 }}>Hyundai Membership Loyalty Card</div>
                <div style={{ fontSize: 20, fontWeight: 800, marginTop: 4 }}>{detailRow.memberName}</div>
                <div className="mono" style={{ fontSize: 13.5, color: '#fef3c7', marginTop: 2 }}>
                  Mã HV: {detailRow.memberNo} · Số thẻ: {detailRow.cc_CardNo || `${detailRow.memberNo}-01`}
                </div>
              </div>
              <div style={{ textAlign: 'right' }}>
                <RankBadge rank={detailRow.cardTypeUse} />
                <div style={{ fontSize: 22, fontWeight: 800, marginTop: 6 }}>{fmtNum(detailRow.pointAvail)} <span style={{ fontSize: 12, fontWeight: 500 }}>điểm</span></div>
                <div style={{ fontSize: 11.5, color: '#fde68a' }}>Biển số: {detailRow.carNo || '—'} · ĐL: {detailRow.dlCodeRegis || '—'}</div>
              </div>
            </div>
          </div>
          <div className="dl">
            {Object.entries(detailRow).map(([k, v]) => (
              <div className="dl-item" key={k}>
                <span className="k">{k}</span>
                <span className="v">{v === null || v === undefined || v === '' ? '—' : String(v)}</span>
              </div>
            ))}
          </div>
        </Modal>
      )}
    </div>
  )
}

function MemberCreateModal({ onClose, onSaved }) {
  const [f, setF] = useState({
    MemberName: '', PhoneNo: '', IDCardNo: '', MemberGender: 'M', DateOfBirth: '1990-01-01',
    CarNo: '', VIN: '', ModelCode: 'SU2ID-CKD', ModelName: 'Hyundai Creta', TradeMarkCode: 'HYUNDAI',
    DLCodeRegis: 'DL001', OrgID: '3253935001', CardTypeUse: 'I', CardTypeInit: 'I',
    PurchaseType: 'BUYNEW', SourceRegisType: 'OFF',
    PointBuyCar: 0, PointIntro: 0, MemberNoIntro: '', PointBuyCreta: 0, PointVoucherNewCar: 0,
    MemAddress: 'Hà Nội', ProvinceCode: '01', DistrictCode: '001',
    WarrantyExpiryDate: '2031-08-01', MemberFilePath: '', Remark: ''
  })
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)
  const up = (k, v) => setF(p => ({ ...p, [k]: v }))

  const calcCreta = async () => {
    setErr('')
    try {
      const r = await api.crdMemberCalcCreta({
        CardTypeUse: f.CardTypeUse, ModelCode: f.ModelCode, VIN: f.VIN, CarNo: f.CarNo, PhoneNo: f.PhoneNo
      })
      const calc = r.data?.crd_MemberRegisCalcPoint
      if (calc) up('PointBuyCreta', calc.pointBuyCreta ?? 0)
    } catch (e) { setErr(e.message) }
  }

  const submit = async (approve) => {
    setErr('')
    if (!f.MemberName.trim() || !f.PhoneNo.trim() || !f.CarNo.trim() || f.VIN.trim().length !== 17) {
      return setErr('Cần nhập đủ Tên hội viên, SĐT, Biển số xe và Số khung VIN (đủ 17 ký tự).')
    }
    setSaving(true)
    try {
      const payload = {
        ...f,
        PointBuyCar: Number(f.PointBuyCar) || 0,
        PointIntro: Number(f.PointIntro) || 0,
        PointBuyCreta: Number(f.PointBuyCreta) || 0,
        PointVoucherNewCar: Number(f.PointVoucherNewCar) || 0,
      }
      const res = approve ? await api.crdMemberSaveAndApprove(payload) : await api.crdMemberSave(payload)
      onSaved(res.data?.crd_Member, approve)
    } catch (e) { setErr(e.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title="Đăng ký Hội viên Loyalty mới (Crd_Member)"
      size="xl"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          <button type="button" id="btn-member-save-draft" className="btn ghost" disabled={saving} onClick={() => submit(false)}>Lưu nháp (Save)</button>
          <button type="button" id="btn-member-save-approve" className="btn" disabled={saving} onClick={() => submit(true)}>
            {saving ? 'Đang lưu...' : 'Lưu & Duyệt (SaveAndApprove)'}
          </button>
        </>
      }
    >
      {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
      <WorkflowStepper steps={MEMBER_STEPS} currentIdx={0} />
      <div className="form-grid">
        <div><label>Tên hội viên *</label><input id="cm-name" value={f.MemberName} onChange={e => up('MemberName', e.target.value)} placeholder="Nguyễn Văn A" /></div>
        <div><label>Số điện thoại *</label><input id="cm-phone" value={f.PhoneNo} onChange={e => up('PhoneNo', e.target.value)} placeholder="0901234567" /></div>
        <div><label>CMT / CCCD</label><input id="cm-idcard" value={f.IDCardNo} onChange={e => up('IDCardNo', e.target.value)} placeholder="001090123456" /></div>
        <div>
          <label>Giới tính</label>
          <select value={f.MemberGender} onChange={e => up('MemberGender', e.target.value)}>
            <option value="M">Nam (M)</option>
            <option value="F">Nữ (F)</option>
          </select>
        </div>
        <div><label>Ngày sinh</label><input type="date" value={f.DateOfBirth} onChange={e => up('DateOfBirth', e.target.value)} /></div>
        <div><label>Biển số xe *</label><input id="cm-carno" value={f.CarNo} onChange={e => up('CarNo', e.target.value)} placeholder="30H-888.99" /></div>
        <div><label>Số khung VIN (17 ký tự) *</label><input id="cm-vin" value={f.VIN} onChange={e => up('VIN', e.target.value)} placeholder="RLHJF202600000888" maxLength={17} /></div>
        <PickerField
          label="Dòng xe (ModelCode)"
          type="carModel"
          value={f.ModelCode}
          onChange={v => up('ModelCode', v)}
          onPickRow={row => up('ModelName', getPropCI(row, 'modelName') || f.ModelName)}
        />
        <div><label>Tên Model</label><input value={f.ModelName} onChange={e => up('ModelName', e.target.value)} /></div>
        <PickerField
          label="Đại lý đăng ký"
          type="dealer"
          value={f.DLCodeRegis}
          onChange={v => up('DLCodeRegis', v)}
          onPickRow={row => up('OrgID', getPropCI(row, 'orgID') || f.OrgID)}
        />
        <div><label>OrgID</label><input value={f.OrgID} onChange={e => up('OrgID', e.target.value)} /></div>
        <div>
          <label>Hạng sử dụng (CardTypeUse)</label>
          <select value={f.CardTypeUse} onChange={e => up('CardTypeUse', e.target.value)}>
            <option value="I">I — Tiêu chuẩn</option><option value="N">N — Mới</option>
            <option value="S">S — Bạc</option><option value="G">G — Vàng</option><option value="P">P — Bạch kim</option>
          </select>
        </div>
        <div>
          <label>Hạng thực (CardTypeInit)</label>
          <select value={f.CardTypeInit} onChange={e => up('CardTypeInit', e.target.value)}>
            <option value="I">I — Tiêu chuẩn</option><option value="N">N — Mới</option>
            <option value="S">S — Bạc</option><option value="G">G — Vàng</option><option value="P">P — Bạch kim</option>
          </select>
        </div>
        <div>
          <label>Loại mua xe</label>
          <select value={f.PurchaseType} onChange={e => up('PurchaseType', e.target.value)}>
            <option value="BUYNEW">BUYNEW (Mua mới)</option><option value="BUYADD">BUYADD (Mua thêm)</option>
            <option value="BUYUSED">BUYUSED (Xe cũ)</option><option value="EXCHANGE">EXCHANGE (Đổi xe)</option>
          </select>
        </div>
        <div>
          <label>Nguồn mở thẻ</label>
          <select value={f.SourceRegisType} onChange={e => up('SourceRegisType', e.target.value)}>
            <option value="OFF">OFF (Tại đại lý)</option><option value="ON">ON (HyundaiMe)</option>
          </select>
        </div>
        <div><label>Điểm mua xe</label><input type="number" value={f.PointBuyCar} onChange={e => up('PointBuyCar', e.target.value)} /></div>
        <div><label>Điểm giới thiệu</label><input type="number" value={f.PointIntro} onChange={e => up('PointIntro', e.target.value)} /></div>
        <PickerField label="HV giới thiệu" type="activeMember" value={f.MemberNoIntro} onChange={v => up('MemberNoIntro', v)} />
        <div>
          <label>Điểm KM Creta</label>
          <div className="picker-box">
            <input type="number" value={f.PointBuyCreta} onChange={e => up('PointBuyCreta', e.target.value)} />
            <button type="button" className="btn gray sm" onClick={calcCreta}>Tính</button>
          </div>
        </div>
        <div><label>Điểm Voucher xe mới</label><input type="number" value={f.PointVoucherNewCar} onChange={e => up('PointVoucherNewCar', e.target.value)} /></div>
        <PickerField label="Tỉnh/TP" type="province" value={f.ProvinceCode} onChange={v => up('ProvinceCode', v)} />
        <PickerField label="Quận/Huyện" type="district" value={f.DistrictCode} onChange={v => up('DistrictCode', v)} />
        <div><label>Địa chỉ</label><input value={f.MemAddress} onChange={e => up('MemAddress', e.target.value)} /></div>
        <div><label>Hồ sơ đính kèm (bắt buộc nếu đặc cách)</label><input value={f.MemberFilePath} onChange={e => up('MemberFilePath', e.target.value)} placeholder="/uploads/hs.pdf" /></div>
        <div><label>Ghi chú</label><input value={f.Remark} onChange={e => up('Remark', e.target.value)} /></div>
      </div>
    </Modal>
  )
}

function MemberEditModal({ member, onClose, onSaved }) {
  const [f, setF] = useState({
    MemberNo: member.memberNo,
    MemberName: member.memberName || '',
    PhoneNo: member.phoneNo || '',
    IDCardNo: member.idCardNo || '',
    MemAddress: member.memAddress || '',
    CarNo: member.carNo || '',
    ModelName: member.modelName || '',
    Remark: member.remark || '',
  })
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const submit = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      if (member.regisStatus === 'PENDING') await api.crdMemberUpdate(f)
      else await api.crdMemberUpdateInfor(f)
      onSaved()
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title={`Cập nhật Hội viên ${member.memberNo} (${member.regisStatus === 'PENDING' ? 'Update' : 'UpdateInfor'})`}
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="cm-edit-form" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu cập nhật'}</button>
        </>
      }
    >
      <form id="cm-edit-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} />}
        <div className="form-grid">
          <div><label>Tên hội viên</label><input value={f.MemberName} onChange={e => setF({ ...f, MemberName: e.target.value })} /></div>
          <div><label>SĐT</label><input value={f.PhoneNo} onChange={e => setF({ ...f, PhoneNo: e.target.value })} /></div>
          <div><label>CMT/CCCD</label><input value={f.IDCardNo} onChange={e => setF({ ...f, IDCardNo: e.target.value })} /></div>
          <div><label>Biển số xe</label><input value={f.CarNo} onChange={e => setF({ ...f, CarNo: e.target.value })} /></div>
          <div><label>Dòng xe</label><input value={f.ModelName} onChange={e => setF({ ...f, ModelName: e.target.value })} /></div>
          <div><label>Địa chỉ</label><input value={f.MemAddress} onChange={e => setF({ ...f, MemAddress: e.target.value })} /></div>
        </div>
        <div><label>Ghi chú</label><input value={f.Remark} onChange={e => setF({ ...f, Remark: e.target.value })} /></div>
      </form>
    </Modal>
  )
}
