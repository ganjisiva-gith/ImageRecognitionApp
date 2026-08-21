export interface AiLabel {
  label: string;
  confidence: number;
}

export interface ImageListItem {
  id: string;
  originalFileName: string;
  contentType: string;
  fileSizeBytes: number;
  width: number;
  height: number;
  status: string;
  uploadedAtUtc: string;
  processedAtUtc: string | null;
  aiSummary: string | null;
}

export interface ImageDetail extends ImageListItem {
  reprocessCount: number;
  aiLabels: AiLabel[];
  ocrText: string | null;
  ocrConfidence: number | null;
  errorMessage: string | null;
}
