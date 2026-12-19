import { Card, Typography } from 'antd'
import { useTranslation } from 'react-i18next'

const { Title, Paragraph } = Typography

/** Legacy API-key gate removed; panel login uses username/password + JWT. */
export default function KeyGate({ onAuthed: _onAuthed }: { onAuthed: () => void }) {
  const { t } = useTranslation('common')

  return (
    <div style={{ minHeight: '100vh', display: 'grid', placeItems: 'center', padding: 24 }}>
      <Card className="sp-glass" style={{ width: 420, maxWidth: '100%' }} variant="borderless">
        <Title level={3}>WinAdmin</Title>
        <Paragraph type="secondary">
          {t('auth.tagline')}
        </Paragraph>
        <Paragraph>
          API key browser login is disabled. Sign in with a username and password, or call the API with the X-API-Key header.
        </Paragraph>
      </Card>
    </div>
  )
}
