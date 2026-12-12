import { QRCodeSVG } from 'qrcode.react';

/**
 * Renders a scannable QR code for a ticket or commuter pass payload.
 * The value is encoded as-is, so a phone camera shows the exact SMARTBUS:... text.
 */
export default function QrCodeView({
  value = '',
  size = 180,
  fgColor = '#0f172a',
  bgColor = '#ffffff',
  className = '',
}) {
  return (
    <div
      className={`inline-block p-2 rounded-xl shadow-inner ${className}`}
      style={{ backgroundColor: bgColor }}
    >
      <QRCodeSVG
        value={value}
        size={size}
        fgColor={fgColor}
        bgColor={bgColor}
        level="M"
        marginSize={2}
        className="block"
      />
    </div>
  );
}
