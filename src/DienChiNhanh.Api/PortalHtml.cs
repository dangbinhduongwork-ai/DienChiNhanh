namespace DienChiNhanh.Api;

/// <summary>
/// Trang web tra cứu tiền điện công khai dành cho khách hàng (GET /portal).
/// </summary>
internal static class PortalHtml
{
    public static string Render() => """
<!DOCTYPE html>
<html lang="vi">
<head>
  <meta charset="UTF-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1.0" />
  <title>Tra cứu tiền điện trực tuyến – Điện Chi Nhánh</title>
  <style>
    :root {
      --bg: #0b1120;
      --card: #111827;
      --border: #1f2937;
      --text: #f3f4f6;
      --muted: #9ca3af;
      --accent: #38bdf8;
      --accent-dark: #0284c7;
      --ok-bg: rgba(16, 185, 129, 0.14);
      --ok-text: #34d399;
      --warn-bg: rgba(245, 158, 11, 0.14);
      --warn-text: #fbbf24;
      --err-bg: rgba(239, 68, 68, 0.14);
      --err-text: #f87171;
    }
    * { box-sizing: border-box; }
    body {
      margin: 0;
      font-family: "Segoe UI", system-ui, -apple-system, sans-serif;
      background: radial-gradient(circle at top, #172554 0%, var(--bg) 55%);
      color: var(--text);
      min-height: 100vh;
      padding: 32px 16px;
    }
    .container {
      max-width: 780px;
      margin: 0 auto;
    }
    .header {
      text-align: center;
      margin-bottom: 24px;
    }
    .badge {
      display: inline-block;
      padding: 4px 12px;
      border-radius: 999px;
      background: rgba(56, 189, 248, 0.12);
      border: 1px solid rgba(56, 189, 248, 0.35);
      color: var(--accent);
      font-size: 12px;
      font-weight: 600;
      letter-spacing: 0.4px;
      margin-bottom: 10px;
    }
    h1 { margin: 0 0 6px; font-size: 26px; }
    p.sub { margin: 0; color: var(--muted); font-size: 14px; }
    .card {
      background: var(--card);
      border: 1px solid var(--border);
      border-radius: 16px;
      padding: 20px;
      box-shadow: 0 20px 40px rgba(0, 0, 0, 0.35);
      margin-bottom: 18px;
    }
    .form-grid {
      display: grid;
      grid-template-columns: 2fr 1fr 1fr auto;
      gap: 12px;
      align-items: end;
    }
    @media (max-width: 680px) {
      .form-grid { grid-template-columns: 1fr; }
    }
    label {
      display: block;
      font-size: 12px;
      color: var(--muted);
      margin-bottom: 6px;
      font-weight: 600;
    }
    input {
      width: 100%;
      padding: 10px 12px;
      border-radius: 10px;
      border: 1px solid #374151;
      background: #0f172a;
      color: var(--text);
      font-size: 14px;
      outline: none;
    }
    input:focus { border-color: var(--accent); }
    button {
      padding: 10px 20px;
      border-radius: 10px;
      border: 0;
      background: linear-gradient(135deg, var(--accent), var(--accent-dark));
      color: #fff;
      font-weight: 600;
      font-size: 14px;
      cursor: pointer;
      height: 40px;
    }
    button:disabled { opacity: 0.6; cursor: not-allowed; }
    .alert {
      padding: 12px 14px;
      border-radius: 10px;
      font-size: 14px;
      margin-top: 14px;
      display: none;
    }
    .alert.err { display: block; background: var(--err-bg); color: var(--err-text); border: 1px solid rgba(239,68,68,0.3); }
    .meta-grid {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: 10px 18px;
      margin-bottom: 16px;
      font-size: 14px;
    }
    @media (max-width: 600px) {
      .meta-grid { grid-template-columns: 1fr; }
    }
    .meta-item span { color: var(--muted); display: block; font-size: 12px; }
    .meta-item strong { font-size: 14px; }
    .status-pill {
      display: inline-block;
      padding: 4px 10px;
      border-radius: 999px;
      font-size: 12px;
      font-weight: 700;
    }
    .status-ok { background: var(--ok-bg); color: var(--ok-text); }
    .status-wait { background: var(--warn-bg); color: var(--warn-text); }
    table {
      width: 100%;
      border-collapse: collapse;
      font-size: 13px;
      margin-top: 8px;
    }
    th, td {
      padding: 9px 8px;
      border-bottom: 1px solid var(--border);
      text-align: left;
    }
    th { color: var(--muted); font-weight: 600; }
    td.num, th.num { text-align: right; font-variant-numeric: tabular-nums; }
    .totals {
      margin-top: 14px;
      display: flex;
      flex-direction: column;
      gap: 6px;
      align-items: flex-end;
      font-size: 14px;
    }
    .totals .grand {
      font-size: 20px;
      font-weight: 800;
      color: var(--accent);
    }
  </style>
</head>
<body>
  <div class="container">
    <div class="header">
      <div class="badge">CỔNG TRA CỨU KHÁCH HÀNG • ĐIỆN CHI NHÁNH</div>
      <h1>Tra cứu hóa đơn tiền điện</h1>
      <p class="sub">Nhập mã khách hàng để xem chi tiết chỉ số, sản lượng bậc thang và trạng thái thanh toán.</p>
    </div>

    <div class="card">
      <form id="lookupForm" class="form-grid">
        <div>
          <label for="customerCode">Mã khách hàng</label>
          <input id="customerCode" type="text" placeholder="Ví dụ: KH001" required />
        </div>
        <div>
          <label for="periodMonth">Tháng (tùy chọn)</label>
          <input id="periodMonth" type="number" min="1" max="12" placeholder="Mới nhất" />
        </div>
        <div>
          <label for="periodYear">Năm (tùy chọn)</label>
          <input id="periodYear" type="number" min="2000" max="2100" placeholder="Mới nhất" />
        </div>
        <button id="submitBtn" type="submit">Tra cứu</button>
      </form>
      <div id="errorBox" class="alert err"></div>
    </div>

    <div id="resultCard" class="card" style="display:none;">
      <div style="display:flex; justify-content:space-between; align-items:center; gap:12px; margin-bottom:16px; flex-wrap:wrap;">
        <div>
          <div style="font-size:12px; color:var(--muted);">HÓA ĐƠN GIÁ TRỊ GIA TĂNG</div>
          <div id="invNumber" style="font-size:18px; font-weight:700;"></div>
        </div>
        <div id="statusBadge"></div>
      </div>

      <div class="meta-grid">
        <div class="meta-item"><span>Khách hàng</span><strong id="custInfo"></strong></div>
        <div class="meta-item"><span>Kỳ thanh toán &amp; Công tơ</span><strong id="periodMeter"></strong></div>
        <div class="meta-item"><span>Địa chỉ</span><strong id="custAddr"></strong></div>
        <div class="meta-item"><span>Chỉ số tiêu thụ</span><strong id="indexInfo"></strong></div>
      </div>

      <table>
        <thead>
          <tr>
            <th>Bậc</th>
            <th>Định mức</th>
            <th class="num">Sản lượng (kWh)</th>
            <th class="num">Đơn giá (đ)</th>
            <th class="num">Thành tiền (đ)</th>
          </tr>
        </thead>
        <tbody id="tierRows"></tbody>
      </table>

      <div class="totals">
        <div>Tiền điện trước thuế: <strong id="subtotalVnd"></strong></div>
        <div>Thuế GTGT: <strong id="vatVnd"></strong></div>
        <div class="grand">Tổng thanh toán: <span id="totalVnd"></span></div>
      </div>
    </div>
  </div>

  <script>
    const fmt = (n) => Number(n || 0).toLocaleString('vi-VN') + ' đ';
    const form = document.getElementById('lookupForm');
    const errorBox = document.getElementById('errorBox');
    const resultCard = document.getElementById('resultCard');
    const submitBtn = document.getElementById('submitBtn');

    form.addEventListener('submit', async (e) => {
      e.preventDefault();
      errorBox.style.display = 'none';
      resultCard.style.display = 'none';

      const code = document.getElementById('customerCode').value.trim();
      const month = document.getElementById('periodMonth').value.trim();
      const year = document.getElementById('periodYear').value.trim();

      const params = new URLSearchParams({ customerCode: code });
      if (month) params.set('periodMonth', month);
      if (year) params.set('periodYear', year);

      submitBtn.disabled = true;
      submitBtn.textContent = 'Đang tra cứu...';

      try {
        const res = await fetch('/api/public/lookup?' + params.toString());
        const data = await res.json();
        if (!res.ok) {
          throw new Error(data.error || 'Không tìm thấy hóa đơn.');
        }

        document.getElementById('invNumber').textContent = data.invoiceNumber;
        document.getElementById('custInfo').textContent = data.customerCode + ' – ' + data.customerName;
        document.getElementById('periodMeter').textContent =
          'Tháng ' + String(data.periodMonth).padStart(2, '0') + '/' + data.periodYear + ' • Công tơ ' + data.meterSerialNumber;
        document.getElementById('custAddr').textContent = data.customerAddress;
        document.getElementById('indexInfo').textContent =
          data.oldIndex + ' → ' + data.newIndex + ' (' + data.consumptionKwh + ' kWh)';

        const badge = document.getElementById('statusBadge');
        badge.className = 'status-pill ' + (data.isPaid ? 'status-ok' : 'status-wait');
        badge.textContent = data.isPaid ? 'ĐÃ THANH TOÁN' : 'CHỜ THANH TOÁN';

        const tbody = document.getElementById('tierRows');
        tbody.innerHTML = '';
        for (const line of data.lines || []) {
          const tr = document.createElement('tr');
          tr.innerHTML =
            '<td>Bậc ' + line.tierOrder + '</td>' +
            '<td>' + line.rangeLabel + '</td>' +
            '<td class="num">' + Number(line.kwh).toLocaleString('vi-VN') + '</td>' +
            '<td class="num">' + Number(line.unitPriceVnd).toLocaleString('vi-VN') + '</td>' +
            '<td class="num">' + Number(line.amountVnd).toLocaleString('vi-VN') + '</td>';
          tbody.appendChild(tr);
        }

        document.getElementById('subtotalVnd').textContent = fmt(data.subtotalVnd);
        document.getElementById('vatVnd').textContent = fmt(data.vatAmountVnd);
        document.getElementById('totalVnd').textContent = fmt(data.totalVnd);
        resultCard.style.display = 'block';
      } catch (err) {
        errorBox.textContent = err.message || 'Lỗi tra cứu dữ liệu.';
        errorBox.style.display = 'block';
      } finally {
        submitBtn.disabled = false;
        submitBtn.textContent = 'Tra cứu';
      }
    });
  </script>
</body>
</html>
""";
}
