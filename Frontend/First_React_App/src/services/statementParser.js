const FIELD = '|~ACSTATS~|';
const EXAMPLE = '|~EXAMPLE~|';
const IO = '|~IO~|';

// Contract: Backend.Application.Services.ProblemStatementSerializer (ACSTATS3).
export function parseStatement(raw) {
  const text = typeof raw === 'string' ? raw : '';
  const fields = text.split(FIELD);
  if (fields[0] !== 'ACSTATS3') {
    if (/^ACSTATS\d+$/.test(fields[0]) && fields.length > 1) return {kind:'unsupported'};
    return {kind:'plain', statement:text};
  }
  if (fields.length !== 9) return {kind:'invalid'};
  const [,timeLimit,memoryLimit,statement,input,output,examplesText,explanation,notes] = fields;
  const examples=[];
  if (examplesText !== '') {
    for (const example of examplesText.split(EXAMPLE)) {
      const pair=example.split(IO);
      if (pair.length !== 2) return {kind:'invalid'};
      examples.push({input:pair[0],output:pair[1]});
    }
  }
  return {kind:'structured',timeLimit,memoryLimit,statement,input,output,examples,explanation,notes};
}
