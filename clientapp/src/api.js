const V1_BASE = '/api/v1'

export function qs(params = {}) {
  const sp = new URLSearchParams()
  for (const [k, v] of Object.entries(params)) {
    if (v !== undefined && v !== null && String(v).trim() !== '') {
      sp.set(k, String(v).trim())
    }
  }
  const s = sp.toString()
  return s ? `?${s}` : ''
}

export async function apiFetch(path, opts = {}) {
  const url = path.startsWith('/api/') ? path : V1_BASE + path
  const res = await fetch(url, {
    credentials: 'same-origin',
    headers: { 'Content-Type': 'application/json', ...(opts.headers || {}) },
    ...opts,
    body: opts.body !== undefined ? JSON.stringify(opts.body) : undefined
  })
  const text = await res.text()
  let data = null
  try { data = text ? JSON.parse(text) : null } catch { data = text }
  if (!res.ok || (data && typeof data === 'object' && data.success === false)) {
    const code = data?.errorCode || data?.ErrorCode ? `[${data.errorCode || data.ErrorCode}] ` : ''
    const msg = data?.error || data?.errorMessage || data?.ErrorMessage || data?.message || data?.Message || data?.title || (typeof data === 'string' && data) || `Lỗi HTTP ${res.status}`
    throw new Error(code + msg)
  }
  return data
}

export function extractList(res, preferredKey = '') {
  if (!res) return { items: [], total: 0, raw: res }
  if (Array.isArray(res)) return { items: res, total: res.length, raw: res }

  const findArr = (obj) => {
    if (!obj || typeof obj !== 'object') return null
    if (preferredKey) {
      const lowPref = preferredKey.toLowerCase()
      for (const k of Object.keys(obj)) {
        if (k.toLowerCase() === lowPref && Array.isArray(obj[k])) return obj[k]
      }
    }
    const stdKeys = ['dataList', 'DataList', 'items', 'Items', 'rows', 'Rows', 'results', 'Results']
    for (const k of stdKeys) {
      if (Array.isArray(obj[k])) return obj[k]
    }
    for (const k of Object.keys(obj)) {
      if (k.toLowerCase().startsWith('lst_') && Array.isArray(obj[k])) return obj[k]
    }
    if (Array.isArray(obj.data)) return obj.data
    if (Array.isArray(obj.Data)) return obj.Data
    return null
  }

  let items = findArr(res)
  if (!items && res.data && typeof res.data === 'object') items = findArr(res.data)
  if (!items && res.Data && typeof res.Data === 'object') items = findArr(res.Data)
  if (!items) items = []

  const total =
    res.data?.itemCount ?? res.data?.ItemCount ?? res.data?.total ?? res.data?.Total ??
    res.mySummaryTable?.myCount ?? res.MySummaryTable?.MyCount ??
    res.myCount ?? res.MyCount ?? res.total ?? res.Total ?? res.count ?? res.Count ?? items.length

  return { items: Array.isArray(items) ? items : [], total: Number(total) || items.length, raw: res }
}

export function downloadCsv(path, params = {}) {
  const url = (path.startsWith('/api/') ? path : V1_BASE + path) + qs(params)
  window.open(url, '_blank')
}

export async function downloadBlob(path, fallbackName, opts = {}) {
  const url = path.startsWith('/api/') ? path : V1_BASE + path
  const res = await fetch(url, {
    credentials: 'same-origin',
    method: opts.method || 'GET',
    headers: opts.body !== undefined ? { 'Content-Type': 'application/json', ...(opts.headers || {}) } : opts.headers,
    body: opts.body !== undefined ? JSON.stringify(opts.body) : undefined
  })
  if (!res.ok) {
    const txt = await res.text().catch(() => '')
    throw new Error(txt || `Lỗi xuất tệp (${res.status})`)
  }
  const blob = await res.blob()
  const cd = res.headers.get('Content-Disposition') || ''
  const m = /filename\*=UTF-8''([^;]+)|filename="?([^";]+)"?/i.exec(cd)
  const fileName = m ? decodeURIComponent(m[1] || m[2]) : fallbackName
  const objUrl = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = objUrl
  a.download = fileName
  document.body.appendChild(a)
  a.click()
  document.body.removeChild(a)
  setTimeout(() => URL.revokeObjectURL(objUrl), 1500)
}

export function exportRowsToCsv(filename, rows) {
  if (!rows || rows.length === 0) return
  const cols = Object.keys(rows[0]).filter(k => rows[0][k] === null || typeof rows[0][k] !== 'object')
  const esc = (v) => `"${String(v ?? '').replace(/"/g, '""')}"`
  const lines = [cols.map(esc).join(',')]
  for (const r of rows) {
    lines.push(cols.map(c => esc(r[c])).join(','))
  }
  const blob = new Blob(['\uFEFF' + lines.join('\r\n')], { type: 'text/csv;charset=utf-8;' })
  const a = document.createElement('a')
  a.href = URL.createObjectURL(blob)
  a.download = filename
  document.body.appendChild(a)
  a.click()
  document.body.removeChild(a)
  URL.revokeObjectURL(a.href)
}

export function fmtMoney(n) {
  if (n === null || n === undefined || n === '') return '—'
  const v = Number(n)
  return Number.isNaN(v) ? String(n) : v.toLocaleString('vi-VN') + 'đ'
}

export function fmtNum(n) {
  if (n === null || n === undefined || n === '') return '—'
  const v = Number(n)
  return Number.isNaN(v) ? String(n) : v.toLocaleString('vi-VN')
}

export function fmtDate(s) {
  if (!s) return '—'
  const str = String(s)
  if (/^\d{4}-\d{2}-\d{2}/.test(str)) return str.slice(0, 10)
  const d = new Date(str)
  return Number.isNaN(d.getTime()) ? str : d.toLocaleDateString('vi-VN')
}

export function fmtDateTime(s) {
  if (!s) return '—'
  const str = String(s)
  if (/^\d{4}-\d{2}-\d{2}[ T]\d{2}:\d{2}/.test(str)) return str.replace('T', ' ').slice(0, 19)
  const d = new Date(str)
  return Number.isNaN(d.getTime()) ? str : d.toLocaleString('vi-VN')
}

export function todayIso() {
  return new Date().toISOString().slice(0, 10)
}

export function monthIso() {
  return new Date().toISOString().slice(0, 7)
}

export function addDaysIso(days) {
  const d = new Date()
  d.setDate(d.getDate() + days)
  return d.toISOString().slice(0, 10)
}

// Lookups used by Popup Pickers across MiniLoyalty
export const lookups = {
  members: (q = '') => apiFetch('/api/crd-member/search', { method: 'POST', body: { MemberName: q || null, Ft_PageIndex: 0, Ft_PageSize: 100 } }).then(r => extractList(r, 'dataList')),
  activeMembers: (q = '') => apiFetch('/api/crd-member/get', { method: 'POST', body: { MemberName: q || null, Ft_PageIndex: 0, Ft_PageSize: 100 } }).then(r => extractList(r, 'lst_Crd_Member')),
  cards: (q = '') => apiFetch('/api/crd-card/search', { method: 'POST', body: { CardNo: q || null, Ft_PageIndex: 0, Ft_PageSize: 100 } }).then(r => extractList(r, 'dataList')),
  dealers: (q = '') => apiFetch('/api/mst-dealercp/get', { method: 'POST', body: { KeyWord: q || null, FlagActive: '1', Ft_PageIndex: 0, Ft_PageSize: 100 } }).then(r => extractList(r, 'lst_Mst_DealerCP')),
  nnts: (q = '') => apiFetch('/api/mst-nnt/get', { method: 'POST', body: { KeyWord: q || null, Ft_PageIndex: 0, Ft_PageSize: 100 } }).then(r => extractList(r, 'lst_Mst_NNT')),
  promotions: (q = '') => apiFetch('/api/mst-promotion-program/get' + qs({ KeyWord: q, Ft_PageSize: 100 })).then(r => extractList(r, 'lst_Mst_PromotionProgram')),
  voucherPrograms: (q = '') => apiFetch('/api/prm-voucher-new-car/get', { method: 'POST', body: { KeyWord: q || null, Ft_PageIndex: 0, Ft_PageSize: 100 } }).then(r => extractList(r, 'lst_Prm_VoucherNewCar')),
  memberVouchers: (q = '') => apiFetch('/api/crd-member-voucher/list' + qs({ Q: q, FlagActive: '1' })).then(r => extractList(r, 'lst_Crd_MemberVoucher')),
  expenseTypes: (q = '') => apiFetch('/api/mst-expense-type/get' + qs({ KeyWord: q, FlagActive: '1', Ft_PageSize: 100 })).then(r => extractList(r, 'lst_Mst_ExpenseType')),
  cardTypes: (q = '') => apiFetch('/api/mst-card-type/get', { method: 'POST', body: { KeyWord: q || null, Ft_PageIndex: 0, Ft_PageSize: 50 } }).then(r => extractList(r, 'lst_Mst_CardType')),
  carModels: (q = '') => apiFetch('/api/mst-car-model/get' + qs({ KeyWord: q, Ft_PageSize: 100 })).then(r => extractList(r, 'lst_Mst_CarModel')),
  provinces: (q = '') => apiFetch('/api/mst-province/get' + qs({ KeyWord: q, Ft_PageSize: 100 })).then(r => extractList(r, 'lst_Mst_Province')),
  districts: (q = '') => apiFetch('/api/mst-district/get' + qs({ KeyWord: q, Ft_PageSize: 100 })).then(r => extractList(r, 'lst_Mst_District')),
  sysUsers: (q = '') => apiFetch('/api/sys-user/search' + qs({ KeyWord: q, Ft_PageSize: 100 })).then(r => extractList(r, 'dataList')),
  sysGroups: (q = '') => apiFetch('/api/sys-group/get' + qs({ KeyWord: q, Ft_PageSize: 100 })).then(r => extractList(r, 'lst_Sys_Group')),
  customers: (q = '') => apiFetch('/api/mst-customer/get', { method: 'POST', body: { KeyWord: q || null, Ft_PageIndex: 0, Ft_PageSize: 100 } }).then(r => extractList(r, 'lst_Mst_Customer')),
}

export const api = {
  // Auth & Dashboard
  login: (b) => apiFetch('/auth/login', { method: 'POST', body: b }),
  me: () => apiFetch('/auth/me'),
  logout: () => apiFetch('/auth/logout', { method: 'POST' }),
  ssoSession: () => apiFetch('/api/auth/session'),
  ssoLogout: () => apiFetch('/api/auth/logout', { method: 'POST' }),
  demoUsers: () => apiFetch('/auth/users-demo'),
  dashboard: () => apiFetch('/dashboard'),
  loyaltySummary: () => apiFetch('/loyalty-summary'),

  // Cổng thông tin hệ thống
  systemAbout: () => apiFetch('/system/about'),
  systemContact: () => apiFetch('/system/contact'),
  systemPortal: () => apiFetch('/system/portal'),
  systemContactInquiries: () => apiFetch('/system/contact-inquiries'),
  systemContactInquiry: (b) => apiFetch('/system/contact-inquiry', { method: 'POST', body: b }),

  // Quick Legacy Loyalty (/api/v1)
  ranks: () => apiFetch('/ranks'),
  quickMembers: (q, rankId, opts) => apiFetch('/members' + qs({ q, rankId }), opts),
  quickMemberGet: (id, opts) => apiFetch(`/members/${id}`, opts),
  quickMemberCreate: (b) => apiFetch('/members', { method: 'POST', body: b }),
  quickMemberEarn: (id, b) => apiFetch(`/members/${id}/earn`, { method: 'POST', body: b }),
  quickMemberRedeem: (id, rewardId) => apiFetch(`/members/${id}/redeem`, { method: 'POST', body: { rewardId } }),
  rewards: () => apiFetch('/rewards'),

  // 1. Crd_Member (Hội viên 1:1)
  crdMembersSearch: (b) => apiFetch('/api/crd-member/search', { method: 'POST', body: b }).then(r => extractList(r, 'dataList')),
  crdMembersActive: (b) => apiFetch('/api/crd-member/get', { method: 'POST', body: b }).then(r => extractList(r, 'lst_Crd_Member')),
  crdMemberByNo: (memberNo) => apiFetch('/api/crd-member/register-by-member-no' + qs({ memberNo })),
  crdMemberSave: (b) => apiFetch('/api/crd-member/save', { method: 'POST', body: b }),
  crdMemberSaveAndApprove: (b) => apiFetch('/api/crd-member/save-and-approve', { method: 'POST', body: b }),
  crdMemberUpdate: (b) => apiFetch('/api/crd-member/update', { method: 'POST', body: b }),
  crdMemberUpdateInfor: (b) => apiFetch('/api/crd-member/update-infor', { method: 'POST', body: b }),
  crdMemberApproveByDealer: (b) => apiFetch('/api/crd-member/approve-by-dealer', { method: 'POST', body: b }),
  crdMemberApprove: (b) => apiFetch('/api/crd-member/approve', { method: 'POST', body: b }),
  crdMemberFinish: (b) => apiFetch('/api/crd-member/finish', { method: 'POST', body: b }),
  crdMemberCancel: (b) => apiFetch('/api/crd-member/cancel', { method: 'POST', body: b }),
  crdMemberDelete: (b) => apiFetch('/api/crd-member/delete', { method: 'POST', body: b }),
  crdMemberCalcCreta: (b) => apiFetch('/api/crd-member/calc-point-buy-creta', { method: 'POST', body: b }),

  // 2. Crd_Card & Crd_CardRank
  crdCardsSearch: (b) => apiFetch('/api/crd-card/search', { method: 'POST', body: b }).then(r => extractList(r, 'dataList')),
  crdCardDetailMember: (memberNo, cardNo) => apiFetch('/api/crd-card/detail-member' + qs({ memberNo, cardNo })),
  crdCardCreate: (b) => apiFetch('/api/crd-card/create', { method: 'POST', body: b }),
  crdCardUpdate: (b) => apiFetch('/api/crd-card/update', { method: 'POST', body: b }),
  crdCardApprove: (b) => apiFetch('/api/crd-card/approve', { method: 'POST', body: b }),
  crdCardCancel: (b) => apiFetch('/api/crd-card/cancel', { method: 'POST', body: b }),
  crdCardDelete: (b) => apiFetch('/api/crd-card/delete', { method: 'POST', body: b }),
  crdCardRequestException: (b) => apiFetch('/api/crd-card/request-exception', { method: 'POST', body: b }),
  crdCardApprException: (b) => apiFetch('/api/crd-card/appr-exception', { method: 'POST', body: b }),
  crdCardRankSearch: (b) => apiFetch('/api/crd-card-rank/search', { method: 'POST', body: b }).then(r => extractList(r, 'dataList')),
  crdCardRankForMember: (b) => apiFetch('/api/crd-card-rank/search-for-member', { method: 'POST', body: b }),
  crdCardRankApproveKeep: (b) => apiFetch('/api/crd-card-rank/approve-rank-keep', { method: 'POST', body: b }),
  crdCardRankApproveDown: (b) => apiFetch('/api/crd-card-rank/approve-rank-down', { method: 'POST', body: b }),
  crdCardRankApproveUp: (b) => apiFetch('/api/crd-card-rank/approve-rank-up', { method: 'POST', body: b }),
  rankPolicies: () => apiFetch('/api/mst-rank-policy/get' + qs({ FlagActive: '1', Ft_PageSize: 50 })).then(r => extractList(r, 'lst_Mst_RankPolicy')),

  // 3. Crd_CardTransaction & Crd_DealSerRO
  crdTxSearch: (b) => apiFetch('/api/crd-card-transaction/search', { method: 'POST', body: b }).then(r => extractList(r, 'dataList')),
  crdTxSearchPromo: (b) => apiFetch('/api/crd-card-transaction/search-promotion', { method: 'POST', body: b }).then(r => extractList(r, 'dataList')),
  crdTxCreate: (b) => apiFetch('/api/crd-card-transaction/create', { method: 'POST', body: b }),
  crdTxServiceTurn: (p) => apiFetch('/api/crd-card-tx-serviceturn/search' + qs(p)).then(r => extractList(r, 'lst_Crd_CardTransactionServiceTurn')),
  dealSerRoSearch: (b) => apiFetch('/api/crd-deal-ser-ro/search', { method: 'POST', body: b }),
  dealSerRoDetail: (no) => apiFetch(`/api/crd-deal-ser-ro/detail/${encodeURIComponent(no)}`),
  dealSerRoCalc: (b) => apiFetch('/api/crd-deal-ser-ro/calc', { method: 'POST', body: b }),
  dealSerRoAdd: (b) => apiFetch('/api/crd-deal-ser-ro/add', { method: 'POST', body: b }),
  mapQueryDealerMember: (p) => apiFetch('/api/map-query-dealer-member/get' + qs(p)).then(r => extractList(r, 'lst_Map_QueryDealer_Member')),
  memberDiscountTxSearch: (p) => apiFetch('/api/crd-member-discount-tx/search' + qs(p)).then(r => extractList(r, 'lst_Crd_MemberDiscountTransaction')),
  memberChangeHistory: (p) => apiFetch('/api/crd-member-change-info/history' + qs(p)),

  // 4. Promotions & Vouchers
  promoGet: (p) => apiFetch('/api/mst-promotion-program/get' + qs(p)),
  promoSave: (b) => apiFetch('/api/mst-promotion-program/save', { method: 'POST', body: b }),
  promoUpdate: (b) => apiFetch('/api/mst-promotion-program/update', { method: 'POST', body: b }),
  promoDelete: (b) => apiFetch('/api/mst-promotion-program/delete', { method: 'POST', body: b }),

  prmVoucherNewCarGet: (b) => apiFetch('/api/prm-voucher-new-car/get', { method: 'POST', body: b }),
  prmVoucherNewCarByCode: (code) => apiFetch('/api/prm-voucher-new-car/by-code' + qs({ PrmVoucherCode: code })),
  prmVoucherNewCarSave: (b) => apiFetch('/api/prm-voucher-new-car/save', { method: 'POST', body: b }),
  prmVoucherNewCarApprove: (b) => apiFetch('/api/prm-voucher-new-car/approve', { method: 'POST', body: b }),
  prmVoucherNewCarFinish: (b) => apiFetch('/api/prm-voucher-new-car/finish', { method: 'POST', body: b }),
  prmVoucherNewCarCancel: (b) => apiFetch('/api/prm-voucher-new-car/cancel', { method: 'POST', body: b }),
  prmVoucherNewCarCalc: (p) => apiFetch('/api/prm-voucher-new-car/calc-prm' + qs(p)),

  prmCarNewGet: (b) => apiFetch('/api/prm-car-new/get', { method: 'POST', body: b }),
  prmCarNewByCode: (code) => apiFetch('/api/prm-car-new/by-code' + qs({ PRMCNCodeSys: code })),
  prmCarNewSave: (b) => apiFetch('/api/prm-car-new/save', { method: 'POST', body: b }),
  prmCarNewApprove: (b) => apiFetch('/api/prm-car-new/approve', { method: 'POST', body: b }),
  prmCarNewFinish: (b) => apiFetch('/api/prm-car-new/finish', { method: 'POST', body: b }),
  prmCarNewCancel: (b) => apiFetch('/api/prm-car-new/cancel', { method: 'POST', body: b }),

  memberChangeSearch: (p) => apiFetch('/api/crd-member-change-info/search' + qs(p)),
  memberChangeByRequest: (requestNo) => apiFetch('/api/crd-member-change-info/by-request' + qs({ RequestNo: requestNo })),
  memberChangeColumns: () => apiFetch('/api/crd-member-change-info/columns'),
  memberChangeSave: (b) => apiFetch('/api/crd-member-change-info/add', { method: 'POST', body: b }),
  memberChangeApprove: (b) => apiFetch('/api/crd-member-change-info/approve', { method: 'POST', body: b }),
  memberChangeFinish: (b) => apiFetch('/api/crd-member-change-info/finish', { method: 'POST', body: b }),
  memberChangeReject: (b) => apiFetch('/api/crd-member-change-info/reject', { method: 'POST', body: b }),
  memberChangeDelete: (b) => apiFetch('/api/crd-member-change-info/delete', { method: 'POST', body: b }),

  memberVoucherList: (p) => apiFetch('/api/crd-member-voucher/list' + qs(p)).then(r => extractList(r, 'lst_Crd_MemberVoucher')),
  memberVoucherWaGet: (memberNo) => apiFetch('/api/crd-member-voucher/wa-get' + qs({ MemberNo: memberNo })).then(r => extractList(r, 'lst_Crd_MemberVoucher')),
  memberVoucherIssue: (b) => apiFetch('/api/crd-member-voucher/issue', { method: 'POST', body: b }),
  memberVoucherUse: (b) => apiFetch('/api/crd-member-voucher/use', { method: 'POST', body: b }),
  memberVoucherTxSearch: (p) => apiFetch('/api/crd-member-voucher-tx/search' + qs(p)).then(r => extractList(r, 'dataList')),

  dealUsePromoDeals: (p) => apiFetch('/api/crd-deal-use-promotion/deals' + qs(p)),
  dealUsePromoForMember: (p) => apiFetch('/api/crd-deal-use-promotion/get-for-member' + qs(p)),
  dealUsePromoByMember: (memberNo) => apiFetch('/api/crd-deal-use-promotion/get-by-member' + qs({ MemberNo: memberNo })),
  dealUsePromoByPhone: (phoneNo) => apiFetch('/api/crd-deal-use-promotion/get-by-phone' + qs({ PhoneNo: phoneNo })),
  dealUsePromoSave: (b) => apiFetch('/api/crd-deal-use-promotion/save', { method: 'POST', body: b }),

  // 5. Generic fetch for catalog modules & reports
  call: (path, method = 'GET', paramsOrBody = undefined) => {
    const m = method.toUpperCase()
    if (m === 'GET' || m === 'DELETE') {
      return apiFetch(path + qs(paramsOrBody || {}), { method: m })
    }
    return apiFetch(path, { method: m, body: paramsOrBody || {} })
  },

  // 6. Export Excel (.xlsx) & PDF (.pdf)
  exportLoyaltyXlsx: () => downloadBlob('/export/loyalty.xlsx', 'hoi-vien-loyalty.xlsx'),
  exportLoyaltyPdf: () => downloadBlob('/export/loyalty.pdf', 'bao-cao-loyalty.pdf'),
  exportOfficialBaoCaoPhanBoDiemXlsx: (p = {}) => downloadBlob('/reports/bao-cao-phan-bo-diem.xlsx' + qs(p), 'BaoCaoPhanBoDiem.xlsx'),
  exportBaoCaoPhanBoDiemXlsx: (p = {}) => downloadBlob('/reports/bao-cao-phan-bo-diem.xlsx' + qs(p), 'BaoCaoPhanBoDiem.xlsx'),
  exportBaoCaoPhanBoDiemPdf: (p = {}) => downloadBlob('/export/bao-cao-phan-bo-diem.pdf' + qs(p), 'BaoCaoPhanBoDiem.pdf'),
  exportMemberCardPdf: (memberId) => downloadBlob(`/export/members/${encodeURIComponent(memberId)}/card.pdf`, `sao-ke-hoi-vien-${memberId}.pdf`),
  exportTableXlsx: (payload) => downloadBlob('/export/table.xlsx', payload?.fileName || 'du-lieu-loyalty.xlsx', { method: 'POST', body: payload }),
  exportTablePdf: (payload) => downloadBlob('/export/table.pdf', payload?.fileName || 'bao-cao-loyalty.pdf', { method: 'POST', body: payload }),

  // 7. Deep Business Workflows (FIFO Expiry, Tier Sync, RO Void Maker-Checker, Batch Voucher, BI)
  fifoSummary: (p) => apiFetch('/points-ledger/fifo-summary' + qs(p)),
  runFifoExpiry: (b) => apiFetch('/points-ledger/run-expiry', { method: 'POST', body: b || {} }),
  reverseTx: (b) => apiFetch('/points-ledger/reverse-tx', { method: 'POST', body: b }),
  tierEval: (p) => apiFetch('/tier-rules/evaluate' + qs(p)),
  tierSync: (b) => apiFetch('/tier-rules/sync-and-apply', { method: 'POST', body: b || {} }),
  roVoidRequests: (p) => apiFetch('/api/crd-deal-ser-ro/void-requests' + qs(p)),
  roVoidRequest: (b) => apiFetch('/api/crd-deal-ser-ro/void-request', { method: 'POST', body: b }),
  roVoidApprove: (b) => apiFetch('/api/crd-deal-ser-ro/void-approve', { method: 'POST', body: b }),
  roVoidReject: (b) => apiFetch('/api/crd-deal-ser-ro/void-reject', { method: 'POST', body: b }),
  batchIssueVouchers: (b) => apiFetch('/api/crd-member-voucher/batch-issue', { method: 'POST', body: b }),
  biLiabilityRedemption: (p) => apiFetch('/api/bi/liability-redemption' + qs(p)),
  biRunPeriodClearing: (b) => apiFetch('/api/bi/period-clearing/run', { method: 'POST', body: b || {} }),

  // 8. CRM BIZ-DEPTH (Dedup/Merge/Enrich, Round-Robin Routing & No-Show Recovery, SavedViews Segments)
  customerDuplicates: (q) => apiFetch('/customers/duplicates' + qs({ q })),
  customerMerge: (b) => apiFetch('/customers/merge', { method: 'POST', body: b }),
  customerEnrich: (id, b) => apiFetch(`/customers/${encodeURIComponent(id)}/enrich`, { method: 'POST', body: b || {} }),
  routingForms: () => apiFetch('/routing-forms'),
  routingFormSave: (b) => apiFetch('/routing-forms', { method: 'POST', body: b }),
  routingFormDelete: (id) => apiFetch(`/routing-forms/${id}`, { method: 'DELETE' }),
  routingFormEvaluate: (id, b) => apiFetch(`/routing-forms/${id}/evaluate`, { method: 'POST', body: b || {} }),
  assignmentPolicies: () => apiFetch('/assignment-policies'),
  assignmentPolicySave: (b) => apiFetch('/assignment-policies', { method: 'POST', body: b }),
  roundRobinNext: (b) => apiFetch('/assignments/round-robin/next', { method: 'POST', body: b || {} }),
  assignmentQueue: (status) => apiFetch('/assignments/queue' + qs({ status })),
  reengagementQueue: (p) => apiFetch('/reengagement/queue' + qs(p || {})),
  bookingCreate: (b) => apiFetch('/bookings', { method: 'POST', body: b }),
  bookingMarkNoShow: (id, b) => apiFetch(`/bookings/${id}/mark-noshow`, { method: 'POST', body: b || {} }),
  reengagementScan: () => apiFetch('/reengagement/scan-and-trigger', { method: 'POST', body: {} }),
  reengagementAdvance: (id, b) => apiFetch(`/reengagement/${id}/advance`, { method: 'POST', body: b || {} }),
  savedViewSegments: (appCode = 'miniloyalty', screenKey = 'crd-members') => apiFetch('/saved-views/segments' + qs({ appCode, screenKey })),
}
