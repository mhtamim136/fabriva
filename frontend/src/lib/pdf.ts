const MAX_PDF_BYTES = 10 * 1024 * 1024;
const PDF_MAGIC = [0x25, 0x50, 0x44, 0x46, 0x2d];

export async function validatePdfFile(file: File): Promise<string | null> {
  if (!file.name.toLowerCase().endsWith('.pdf')) {
    return 'Only .pdf files are allowed.';
  }
  if (file.size === 0) {
    return 'Selected PDF file is empty.';
  }
  if (file.size > MAX_PDF_BYTES) {
    return 'File size must not exceed 10 MB.';
  }

  const slice = await file.slice(0, 5).arrayBuffer();
  const bytes = new Uint8Array(slice);
  const validHeader = bytes.length === 5 && PDF_MAGIC.every((b, idx) => bytes[idx] === b);
  if (!validHeader) {
    return 'Invalid PDF header (%PDF- signature missing).';
  }

  return null;
}
