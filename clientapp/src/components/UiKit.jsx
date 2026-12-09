import React, { useEffect, useRef, useState } from 'react'
import { lookups } from '../api'

export function Flash({ msg, onClose }) {
  if (!msg) return null
  return (
    <div className={`flash ${msg.ok ? 'ok' : 'err'}`} role="alert">
      <span>{msg.text}</span>
      {onClose && <button type="button" className="btn xs gray" onClick={onClose}>×</button>}
    </div>
  )
}

export function StatusBadge({ value }) {
  const v = String(value ?? '').toUpperCase()
  const map = {
    PENDING: ['warning', 'Chờ duyệt (PENDING)'],
    APPROVE1: ['info', 'Duyệt ĐL (APPROVE1)'],
    APPROVE2: ['primary', 'Duyệt HTV (APPROVE2)'],
    APPROVE: ['success', 'Đã duyệt (APPROVE)'],
    FINISH: ['success', 'Hoàn tất (FINISH)'],
    CANCEL: ['dark', 'Đã hủy (CANCEL)'],
    REJECT: ['danger', 'Từ chối (REJECT)'],
    P: ['warning', 'Chờ duyệt (P)'],
    A: ['success', 'Đã duyệt (A)'],
    F: ['success', 'Hoàn tất (F)'],
    C: ['dark', 'Đã hủy (C)'],
    R: ['danger', 'Từ chối (R)'],
    '1': ['success', 'Hoạt động (1)'],
    '0': ['danger', 'Ngưng (0)'],
    ACTIVE: ['success', 'Active'],
    INACTIVE: ['dark', 'InActive'],
    POINTINCREASE: ['success', 'Tích điểm'],
    POINTUSE: ['warning', 'Tiêu điểm'],
    SALES: ['info', 'Mua xe'],
    PRPROGRAM: ['primary', 'Ưu đãi'],
    VOUCHERXM: ['primary', 'Voucher XM'],
    VOUCHERSD: ['warning', 'Dùng Voucher'],
  }
  const [css, text] = map[v] || ['secondary', value || '—']
  return <span className={`badge ${css}`}>{text}</span>
}

export function RankBadge({ rank }) {
  const r = String(rank ?? '').toUpperCase()
  const colors = {
    I: { bg: '#64748b', color: '#fff', label: 'I — Tiêu chuẩn' },
    N: { bg: '#0ea5e9', color: '#fff', label: 'N — Mới' },
    S: { bg: '#9ca3af', color: '#fff', label: 'S — Bạc (Silver)' },
    G: { bg: '#f59e0b', color: '#fff', label: 'G — Vàng (Gold)' },
    P: { bg: '#7c3aed', color: '#fff', label: 'P — Bạch kim (Platinum)' },
  }
  const c = colors[r] || { bg: '#e2e8f0', color: '#334155', label: rank || '—' }
  return <span className="badge" style={{ background: c.bg, color: c.color }}>{c.label}</span>
}

export function Modal({ title, onClose, size = '', top = false, footer, children }) {
  const downOnBackdrop = useRef(false)
  useEffect(() => {
    const onKey = (e) => {
      if (e.key === 'Escape') onClose?.()
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose])

  return (
    <div
      className={`modal-bg ${top ? 'top' : ''}`}
      onMouseDown={e => { downOnBackdrop.current = e.target === e.currentTarget }}
      onClick={e => {
        if (downOnBackdrop.current && e.target === e.currentTarget) onClose?.()
        downOnBackdrop.current = false
      }}
      role="dialog"
      aria-modal="true"
      aria-label={title}
    >
      <div className={`modal ${size}`} onClick={e => e.stopPropagation()}>
        <div className="modal-head">
          <h2>{title}</h2>
          <button type="button" className="btn gray sm" onClick={onClose}>Đóng</button>
        </div>
        <div className="modal-body">{children}</div>
        {footer && <div className="modal-foot">{footer}</div>}
      </div>
    </div>
  )
}

export function Pager({ page, pageSize, total, onPage, onPageSize }) {
  const ps = pageSize || 15
  const pages = Math.max(1, Math.ceil((total || 0) / ps))
  return (
    <div className="pager">
      <div className="row" style={{ gap: 10 }}>
        <span>Trang <b>{page} / {pages}</b> · Tổng <b>{total || 0}</b> bản ghi</span>
        {onPageSize && (
          <label className="row" style={{ margin: 0, gap: 5, fontSize: 12 }}>
            <span>Hiển thị:</span>
            <select
              value={ps}
              onChange={e => onPageSize(Number(e.target.value))}
              style={{ width: 'auto', padding: '4px 8px', fontSize: 12 }}
              aria-label="Số dòng mỗi trang"
            >
              <option value={15}>15 / trang</option>
              <option value={25}>25 / trang</option>
              <option value={50}>50 / trang</option>
            </select>
          </label>
        )}
      </div>
      <div className="row">
        <button type="button" className="btn sm gray" disabled={page <= 1} onClick={() => onPage(page - 1)}>← Trước</button>
        <button type="button" className="btn sm gray" disabled={page >= pages} onClick={() => onPage(page + 1)}>Sau →</button>
      </div>
    </div>
  )
}

export const PICKER_CONFIGS = {
  member: {
    title: 'Chọn Hội viên Loyalty (Crd_Member)',
    fetch: lookups.members,
    keyField: 'memberNo',
    labelField: 'memberName',
    cols: [
      { k: 'memberNo', l: 'Mã HV' },
      { k: 'memberName', l: 'Họ tên' },
      { k: 'phoneNo', l: 'SĐT' },
      { k: 'carNo', l: 'Biển số' },
      { k: 'cardTypeUse', l: 'Hạng' },
      { k: 'pointAvail', l: 'Điểm KD' },
      { k: 'memberStatus', l: 'TT HV' },
    ]
  },
  activeMember: {
    title: 'Chọn Hội viên đang hoạt động (APPROVE)',
    fetch: lookups.activeMembers,
    keyField: 'memberNo',
    labelField: 'memberName',
    cols: [
      { k: 'memberNo', l: 'Mã HV' },
      { k: 'cc_CardNo', l: 'Số thẻ' },
      { k: 'memberName', l: 'Họ tên' },
      { k: 'phoneNo', l: 'SĐT' },
      { k: 'carNo', l: 'Biển số' },
      { k: 'cardTypeUse', l: 'Hạng' },
      { k: 'pointAvail', l: 'Điểm KD' },
    ]
  },
  card: {
    title: 'Chọn Thẻ Hội viên (Crd_Card)',
    fetch: lookups.cards,
    keyField: 'cardNo',
    labelField: 'memberName',
    cols: [
      { k: 'cardNo', l: 'Số thẻ' },
      { k: 'memberNo', l: 'Mã HV' },
      { k: 'memberName', l: 'Tên HV' },
      { k: 'cardTypeUse', l: 'Hạng' },
      { k: 'pointAvail', l: 'Điểm KD' },
      { k: 'cardStatus', l: 'Trạng thái' },
    ]
  },
  dealer: {
    title: 'Chọn Đại lý (Mst_DealerCP)',
    fetch: lookups.dealers,
    keyField: 'dlcpCode',
    labelField: 'dlcpName',
    cols: [
      { k: 'dlcpCode', l: 'Mã ĐL' },
      { k: 'dlcpName', l: 'Tên đại lý' },
      { k: 'dlcpPhoneNo', l: 'SĐT' },
      { k: 'orgID', l: 'OrgID' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  nnt: {
    title: 'Chọn Doanh nghiệp / Đại lý MST (Mst_NNT)',
    fetch: lookups.nnts,
    keyField: 'mst',
    labelField: 'nntFullName',
    cols: [
      { k: 'mst', l: 'MST' },
      { k: 'dlCode', l: 'Mã ĐL' },
      { k: 'nntFullName', l: 'Tên doanh nghiệp' },
      { k: 'dealerType', l: 'Loại ĐL' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  promotion: {
    title: 'Chọn Chương trình Ưu đãi (Mst_PromotionProgram)',
    fetch: lookups.promotions,
    keyField: 'prProgramCode',
    labelField: 'prProgramName',
    cols: [
      { k: 'prProgramCode', l: 'Mã CT' },
      { k: 'prProgramName', l: 'Tên chương trình' },
      { k: 'effDateStart', l: 'Từ ngày' },
      { k: 'effDateEnd', l: 'Đến ngày' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  voucherProgram: {
    title: 'Chọn Chương trình Voucher Xe mới (Prm_VoucherNewCar)',
    fetch: lookups.voucherPrograms,
    keyField: 'prmVoucherCode',
    labelField: 'prmVoucherName',
    cols: [
      { k: 'prmVoucherCode', l: 'Mã CT Voucher' },
      { k: 'prmVoucherName', l: 'Tên chương trình' },
      { k: 'effDateStart', l: 'Từ ngày' },
      { k: 'prmVoucherStatus', l: 'Trạng thái' },
    ]
  },
  memberVoucher: {
    title: 'Chọn Voucher Hội viên (Crd_MemberVoucher)',
    fetch: lookups.memberVouchers,
    keyField: 'voucherNo',
    labelField: 'memberNo',
    cols: [
      { k: 'voucherNo', l: 'Mã Voucher' },
      { k: 'memberNo', l: 'Mã HV' },
      { k: 'memberName', l: 'Hội viên' },
      { k: 'pointVCRemain', l: 'Điểm còn' },
      { k: 'qtyUseVCRemain', l: 'Lượt còn' },
      { k: 'pointExpireDate', l: 'Hết hạn' },
    ]
  },
  expenseType: {
    title: 'Chọn Đối tượng Thanh toán (Mst_ExpenseType)',
    fetch: lookups.expenseTypes,
    keyField: 'expenseType',
    labelField: 'expenseTypeName',
    cols: [
      { k: 'expenseType', l: 'Mã đối tượng' },
      { k: 'expenseTypeName', l: 'Tên đối tượng thanh toán' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  cardType: {
    title: 'Chọn Hạng thẻ (Mst_CardType)',
    fetch: lookups.cardTypes,
    keyField: 'cardType',
    labelField: 'cardTypeName',
    cols: [
      { k: 'cardType', l: 'Mã hạng' },
      { k: 'cardTypeName', l: 'Tên hạng thẻ' },
      { k: 'value', l: 'Cấp bậc' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  carModel: {
    title: 'Chọn Dòng xe (Mst_CarModel)',
    fetch: lookups.carModels,
    keyField: 'modelCode',
    labelField: 'modelName',
    cols: [
      { k: 'modelCode', l: 'Mã Model' },
      { k: 'brandCode', l: 'Nhãn hiệu' },
      { k: 'modelName', l: 'Tên dòng xe' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  province: {
    title: 'Chọn Tỉnh / Thành phố (Mst_Province)',
    fetch: lookups.provinces,
    keyField: 'provinceCode',
    labelField: 'provinceName',
    cols: [
      { k: 'provinceCode', l: 'Mã tỉnh' },
      { k: 'provinceName', l: 'Tên tỉnh/TP' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  district: {
    title: 'Chọn Quận / Huyện (Mst_District)',
    fetch: lookups.districts,
    keyField: 'districtCode',
    labelField: 'districtName',
    cols: [
      { k: 'districtCode', l: 'Mã huyện' },
      { k: 'districtName', l: 'Tên quận/huyện' },
      { k: 'provinceCode', l: 'Tỉnh' },
    ]
  },
  sysUser: {
    title: 'Chọn Người dùng (Sys_User)',
    fetch: lookups.sysUsers,
    keyField: 'userCode',
    labelField: 'userName',
    cols: [
      { k: 'userCode', l: 'UserCode' },
      { k: 'userName', l: 'Họ tên' },
      { k: 'mdcpo_DLCPCode', l: 'Đại lý' },
      { k: 'eMail', l: 'Email' },
    ]
  },
  sysGroup: {
    title: 'Chọn Nhóm quyền (Sys_Group)',
    fetch: lookups.sysGroups,
    keyField: 'groupCode',
    labelField: 'groupName',
    cols: [
      { k: 'groupCode', l: 'Mã nhóm' },
      { k: 'groupName', l: 'Tên nhóm' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  customer: {
    title: 'Chọn Khách hàng (Mst_Customer)',
    fetch: lookups.customers,
    keyField: 'customerCodeSys',
    labelField: 'customerName',
    cols: [
      { k: 'customerCodeSys', l: 'Mã SYS' },
      { k: 'customerCode', l: 'Mã KH' },
      { k: 'customerName', l: 'Tên khách hàng' },
      { k: 'customerPhoneNo', l: 'SĐT' },
    ]
  },
}

export function getPropCI(obj, key) {
  if (!obj || !key) return undefined
  if (obj[key] !== undefined) return obj[key]
  const low = key.toLowerCase()
  for (const k of Object.keys(obj)) {
    if (k.toLowerCase() === low) return obj[k]
  }
  return undefined
}

export function PopupPickerModal({ type, multi = false, onSelect, onClose, title }) {
  const cfg = PICKER_CONFIGS[type]
  const [q, setQ] = useState('')
  const [rows, setRows] = useState([])
  const [loading, setLoading] = useState(true)
  const [err, setErr] = useState('')
  const [picked, setPicked] = useState({})

  const load = async (kw = q) => {
    if (!cfg) return
    setLoading(true); setErr('')
    try {
      const r = await cfg.fetch(kw)
      setRows(r.items || [])
    } catch (e) { setErr(e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load('') }, [type])

  if (!cfg) return null

  const toggle = (row) => {
    const k = String(getPropCI(row, cfg.keyField) ?? '')
    setPicked(prev => {
      const next = { ...prev }
      if (next[k]) delete next[k]
      else next[k] = row
      return next
    })
  }

  const confirmMulti = () => {
    const arr = Object.values(picked)
    if (arr.length > 0) onSelect(arr)
    onClose()
  }

  return (
    <Modal
      title={title || cfg.title}
      size="wide"
      top
      onClose={onClose}
      footer={multi ? (
        <>
          <span className="muted" style={{ marginRight: 'auto' }}>Đã chọn: <b>{Object.keys(picked).length}</b> dòng</span>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="button" className="btn" disabled={Object.keys(picked).length === 0} onClick={confirmMulti}>
            Áp dụng ({Object.keys(picked).length})
          </button>
        </>
      ) : null}
    >
      <div className="toolbar">
        <input
          style={{ flex: 1 }}
          placeholder="Nhập mã / tên để lọc nhanh..."
          value={q}
          onChange={e => setQ(e.target.value)}
          onKeyDown={e => e.key === 'Enter' && load(q)}
          autoFocus
        />
        <button type="button" className="btn sm" onClick={() => load(q)}>Tìm kiếm</button>
      </div>
      {err && <Flash msg={{ ok: false, text: err }} />}
      <div className="table-wrap" style={{ maxHeight: 420, overflowY: 'auto' }}>
        <table>
          <thead>
            <tr>
              {multi && <th style={{ width: 34 }}>Chọn</th>}
              {cfg.cols.map(c => <th key={c.k}>{c.l}</th>)}
              {!multi && <th style={{ width: 76 }}>Thao tác</th>}
            </tr>
          </thead>
          <tbody>
            {loading && <tr><td colSpan={cfg.cols.length + 1} className="muted center" style={{ padding: 18 }}>Đang tải dữ liệu thực từ API...</td></tr>}
            {!loading && rows.length === 0 && <tr><td colSpan={cfg.cols.length + 1} className="muted center" style={{ padding: 18 }}>Không có dữ liệu phù hợp.</td></tr>}
            {!loading && rows.map((row, idx) => {
              const kv = String(getPropCI(row, cfg.keyField) ?? idx)
              const isSel = Boolean(picked[kv])
              return (
                <tr key={kv + '_' + idx} className="clickable" onClick={() => multi ? toggle(row) : (onSelect(row), onClose())}>
                  {multi && <td className="center"><input type="checkbox" checked={isSel} onChange={() => toggle(row)} onClick={e => e.stopPropagation()} /></td>}
                  {cfg.cols.map(c => <td key={c.k} className={c.k === cfg.keyField ? 'mono' : ''}>{String(getPropCI(row, c.k) ?? '—')}</td>)}
                  {!multi && (
                    <td>
                      <button type="button" className="btn xs" onClick={e => { e.stopPropagation(); onSelect(row); onClose() }}>Chọn</button>
                    </td>
                  )}
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>
    </Modal>
  )
}

export function PickerField({ label, type, value, onChange, onPickRow, placeholder, required, readOnly }) {
  const [open, setOpen] = useState(false)
  const cfg = PICKER_CONFIGS[type]
  return (
    <div>
      {label && <label>{label}{required && <span style={{ color: 'var(--danger)' }}> *</span>}</label>}
      <div className="picker-box">
        <input
          value={value ?? ''}
          onChange={e => onChange(e.target.value)}
          placeholder={placeholder || `Nhập hoặc chọn ${label || type}...`}
          readOnly={readOnly}
          required={required}
        />
        <button type="button" className="btn ghost sm" title={`Mở popup chọn ${cfg?.title || type}`} onClick={() => setOpen(true)}>
          Chọn
        </button>
      </div>
      {open && (
        <PopupPickerModal
          type={type}
          onClose={() => setOpen(false)}
          onSelect={(row) => {
            const val = getPropCI(row, cfg.keyField) ?? ''
            onChange(String(val))
            if (onPickRow) onPickRow(row)
          }}
        />
      )}
    </div>
  )
}
